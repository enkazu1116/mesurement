// measure-board.js (fixed: zoom reset & tap not firing)

export async function ensureSvg(host, url, dotnetRef, diagramKey) {
    const has = host && host.querySelector && host.querySelector("svg");
    if (!has) {
        await loadSvg(host, url, dotnetRef, diagramKey);
    }
}

// ---------- util: cleanup ----------
function attachCleanup(host) {
    if (host._mbCleanup) {
        try { host._mbCleanup(); } catch { }
        host._mbCleanup = null;
    }
    const offs = [];
    const on = (el, type, fn, opts) => {
        el.addEventListener(type, fn, opts);
        offs.push(() => { try { el.removeEventListener(type, fn, opts); } catch { } });
    };
    host._mbCleanup = () => { offs.forEach(f => f()); };
    return { on };
}

// ---------- util: find tap target robustly ----------
function findMeasureTargetFromEvent(e, svg) {
    const path = (e.composedPath && e.composedPath()) || [];
    for (const node of path) {
        if (!node || node === window || node === document) continue;
        if (node instanceof Element) {
            if (node.hasAttribute &&
                (node.hasAttribute("data-measure-id") || node.hasAttribute("data-measure-label-for"))) {
                return node;
            }
            const c = node.closest?.("[data-measure-id],[data-measure-label-for]");
            if (c && svg.contains(c)) return c;
        }
        if (node === svg) break;
    }
    return null;
}

export async function loadSvg(host, url, dotnetRef, diagramKey) {
    if (!host) return;

    const { on } = attachCleanup(host);
    host.innerHTML = "";

    // ---- fetch SVG ----
    let svgText = "";
    try {
        const res = await fetch(url, { cache: "no-store" });
        if (!res.ok) throw new Error("fetch failed");
        svgText = await res.text();
    } catch {
        host.innerHTML = `<div style="color:#b00">SVG読み込み失敗: ${url}</div>`;
        return;
    }
    host.insertAdjacentHTML("afterbegin", svgText);

    const svg = host.querySelector("svg");
    if (!svg) return;

    // ---- ensure viewBox ----
    let vb = { x: 0, y: 0, w: 0, h: 0 };
    if (svg.hasAttribute("viewBox")) {
        const a = svg.getAttribute("viewBox").trim().split(/\s+|,/).map(Number);
        vb = { x: a[0], y: a[1], w: a[2], h: a[3] };
    } else {
        const bb = svg.getBBox();
        vb = { x: bb.x, y: bb.y, w: Math.max(1, bb.width), h: Math.max(1, bb.height) };
        svg.setAttribute("viewBox", `${vb.x} ${vb.y} ${vb.w} ${vb.h}`);
    }

    // ---- state ----
    const state = { scale: 1, min: 0.6, max: 6 };
    let userInteracted = false; // ← これが true になったら自動フィットを止める

    const applySize = () => {
        svg.style.width = (vb.w * state.scale) + "px";
        svg.style.height = (vb.h * state.scale) + "px";
    };

    const centerContent = () => {
        host.scrollLeft = Math.max(0, (svg.clientWidth - host.clientWidth) / 2);
        host.scrollTop = Math.max(0, (svg.clientHeight - host.clientHeight) / 2);
    };

    const fitToHost = () => {
        const hostW = host.clientWidth || 1;
        const hostH = host.clientHeight || 1;
        const s = Math.min(hostW / vb.w, hostH / vb.h) * 0.95;
        state.scale = Math.max(state.min, Math.min(state.max, s));
        applySize();
        centerContent();
    };

    fitToHost();

    // ---- ResizeObserver: 端末回転など「コンテナ大変化」のみ再フィット。操作後は無効化 ----
    let lastW = host.clientWidth, lastH = host.clientHeight;
    if (window.ResizeObserver) {
        const ro = new ResizeObserver(() => {
            if (userInteracted) return; // ← 操作後はリフィットしない
            const w = host.clientWidth, h = host.clientHeight;
            const dw = Math.abs(w - lastW), dh = Math.abs(h - lastH);
            // 10px超変化でのみ再フィット（微妙なスクロールバー出現でのループを避ける）
            if (dw > 10 || dh > 10) {
                lastW = w; lastH = h;
                fitToHost();
            }
        });
        ro.observe(host);
        // cleanup
        const oldCleanup = host._mbCleanup;
        host._mbCleanup = () => { try { ro.disconnect(); } catch { } try { oldCleanup(); } catch { } };
    }

    // ================== interactions ==================

    // --- tap detection on HOST (not svg) so pointer capture doesn't break it ---
    const TAP_MOVE_PX = 8, DOUBLE_TAP_MS = 300;
    let tap = { pointerId: null, downX: 0, downY: 0, tsDown: 0, lastTapTs: 0, candidateEl: null };

    on(host, "pointerdown", (e) => {
        tap.pointerId = e.pointerId;
        tap.downX = e.clientX; tap.downY = e.clientY;
        tap.tsDown = performance.now();
        tap.candidateEl = findMeasureTargetFromEvent(e, svg);
        //e.preventDefault(); // 追加（UAスクロールの先取りを抑止）
    }, { passive: true });

    on(host, "pointerup", (e) => {
        if (tap.pointerId !== e.pointerId) return;

        const dx = e.clientX - tap.downX, dy = e.clientY - tap.downY;
        const moved2 = dx * dx + dy * dy;
        const isTap = moved2 <= (TAP_MOVE_PX * TAP_MOVE_PX);

        const now = performance.now();
        const isDouble = (now - tap.lastTapTs) < DOUBLE_TAP_MS;

        if (isTap) {
            if (isDouble) {
                e.preventDefault(); e.stopPropagation();
                state.scale = 1; applySize(); centerContent();
                tap.lastTapTs = 0;
            } else {
                const target = tap.candidateEl || findMeasureTargetFromEvent(e, svg);
                if (target && svg.contains(target)) {
                    const id = target.getAttribute("data-measure-id") ||
                        target.getAttribute("data-measure-label-for");
                    if (id) {
                        e.preventDefault(); e.stopPropagation();
                        dotnetRef.invokeMethodAsync("OnSvgItemClicked", diagramKey, id);
                    }
                }
                tap.lastTapTs = now;
            }
        }
        tap.pointerId = null; tap.candidateEl = null;
    }, { passive: false });

    // --- 1-finger drag scroll / 2-finger pinch zoom ---
    const pointers = new Map();  // pointerId -> last event
    let dragScroll = { isDragging: false, startX: 0, startY: 0, startLeft: 0, startTop: 0 };
    let pinchStart = null;       // {dist, scale}

    const getDist = () => {
        const ps = [...pointers.values()];
        if (ps.length < 2) return 0;
        const [p1, p2] = ps;
        return Math.hypot(p1.clientX - p2.clientX, p1.clientY - p2.clientY);
    };
    const getCenter = () => {
        const ps = [...pointers.values()];
        const [p1, p2] = ps;
        return { x: (p1.clientX + p2.clientX) / 2, y: (p1.clientY + p2.clientY) / 2 };
    };

    const setScaleAtHostPoint = (newScale, anchorClient) => {
        newScale = Math.max(state.min, Math.min(state.max, newScale));
        const prev = state.scale;
        if (Math.abs(newScale - prev) < 1e-6) return;
        userInteracted = true; // ← 以後リフィット無効

        const hostRect = host.getBoundingClientRect();
        const anchorX = anchorClient.x - hostRect.left + host.scrollLeft;
        const anchorY = anchorClient.y - hostRect.top + host.scrollTop;

        const contentX = anchorX / prev;
        const contentY = anchorY / prev;

        state.scale = newScale;
        applySize();

        host.scrollLeft = contentX * newScale - (anchorClient.x - hostRect.left);
        host.scrollTop = contentY * newScale - (anchorClient.y - hostRect.top);
    };

    on(host, "pointerdown", (e) => {
        host.setPointerCapture?.(e.pointerId);
        pointers.set(e.pointerId, e);

        if (pointers.size === 1) {
            dragScroll.isDragging = true;
            dragScroll.startX = e.clientX; dragScroll.startY = e.clientY;
            dragScroll.startLeft = host.scrollLeft; dragScroll.startTop = host.scrollTop;
        } else if (pointers.size === 2) {
            userInteracted = true;
            pinchStart = { dist: getDist(), scale: state.scale, center: getCenter() };
        }
    }, { passive: true });

    on(host, "pointermove", (e) => {
        if (!pointers.has(e.pointerId)) return;
        pointers.set(e.pointerId, e);

        if (pointers.size === 1 && dragScroll.isDragging) {
            e.preventDefault();
            const dx = e.clientX - dragScroll.startX;
            const dy = e.clientY - dragScroll.startY;
            host.scrollLeft = dragScroll.startLeft - dx;
            host.scrollTop = dragScroll.startTop - dy;
        } else if (pointers.size === 2 && pinchStart) {
            const dist = getDist();
            if (dist > 0) {
                const ratio = dist / pinchStart.dist;
                const center = getCenter();
                setScaleAtHostPoint(pinchStart.scale * ratio, center);
            }
        }
    }, { passive: false });

    const endPointer = (e) => {
        if (pointers.has(e.pointerId)) pointers.delete(e.pointerId);
        if (pointers.size < 2) pinchStart = null;
        if (pointers.size === 0) dragScroll.isDragging = false;
    };
    on(host, "pointerup", endPointer, { passive: true });
    on(host, "pointercancel", endPointer, { passive: true });
    on(host, "pointerleave", endPointer, { passive: true });

    // Ctrl+Wheel zoom (PC)
    on(host, "wheel", (e) => {
        if (!e.ctrlKey) return; // 通常ホイールはスクロール優先
        e.preventDefault();
        userInteracted = true;
        const factor = Math.exp((-e.deltaY) * 0.0015);
        const newScale = state.scale * factor;
        setScaleAtHostPoint(newScale, { x: e.clientX, y: e.clientY });
    }, { passive: false });
}

// ---- grayscale done mark ----
export function markDone(host, itemId, done) {
    setAlert(host, itemId, false);

    if (!host) {
        return;
    }
    const svg = host.querySelector("svg");
    if (!svg) {
        return;
    }

    let el = svg.querySelector(`[data-measure-id="${itemId}"]`);
    if (!el) {
        el = svg.querySelector(`use[href$="#${itemId}"], use[xlink\\:href$="#${itemId}"]`);
    }

    if (el) {
        el.classList.toggle("mb-done", !!done);
    }

    svg.querySelectorAll(`[data-measure-label-for="${itemId}"]`)
        .forEach(lbl => lbl.classList.toggle("mb-done", !!done));

}

// 警告設定
export function setAlert(host, itemId, alert) {
    if (!host) {
        return;
    }
    const svg = host.querySelector("svg");
    if (!svg) {
        return;
    }

    const el = svg.querySelector(`[data-measure-id="${itemId}"]`);
    if (!el) {
        el = svg.querySelector(`use[href$="#${itemId}"], use[xlink\\:href$="#${itemId}"]`);
    }

    if (el) {
        if (alert) {
            el.classList.toggle("mb-alert", !!alert);
            el.classList.remove("mb-done");
        }
        else {
            el.classList.remove("mb-alert");
        }
    }

    svg.querySelectorAll(`[data-measure-label-for="${itemId}"]`)
        .forEach(lbl => lbl.classList.toggle("mb-alert", !!alert));

    svg.querySelectorAll(`[data-measure-label-for="${itemId}"]`)
        .forEach(lbl => lbl.classList.remove("mb-done"));
}