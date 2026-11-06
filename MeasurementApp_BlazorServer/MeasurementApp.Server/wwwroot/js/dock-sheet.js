// dock-sheet.js
// 使い方: initDockSheet("dockSheet", { initial:0.30, snaps:[0.30,0.70,1.0], headerId:"dockHeader", contentId:"list_top" });
// API: snapDockSheet("dockSheet", 1.0) など

const sheets = new Map();

export function initDockSheet(id, opts) {
    const el = document.getElementById(id);
    if (!el) return;
    const header = document.getElementById(opts?.headerId) || el.querySelector(".dock-header");
    const content = document.getElementById(opts?.contentId) || el.querySelector(".dock-content");

    const conf = {
        initial: clamp01(opts?.initial ?? 0.30),
        snaps: (opts?.snaps ?? [0.30, 0.70, 1.0]).map(clamp01),
        header, content,
        hVh: 0 // 現在の高さ（vh）
    };

    // 初期高さ
    setHeightVH(el, conf.initial * 100);
    conf.hVh = conf.initial * 100;

    // ドラッグ操作
    let dragging = false;
    let startY = 0;
    let startVh = conf.hVh;

    const onDown = (e) => {
        dragging = true;
        startY = getClientY(e);
        startVh = conf.hVh;
        el.style.transition = "none";
        // ヘッダ操作中はコンテンツのスクロールを抑制
        conf.content.style.pointerEvents = "none";
        e.preventDefault();
    };
    const onMove = (e) => {
        if (!dragging) return;
        const dy = startY - getClientY(e); // 上へドラッグで増える
        const vhDelta = (dy / window.innerHeight) * 100;
        const next = clamp(20, 100, startVh + vhDelta); // 20vh〜100vh に制限
        setHeightVH(el, next);
        conf.hVh = next;
        e.preventDefault();
    };
    const onUp = (e) => {
        if (!dragging) return;
        dragging = false;
        conf.content.style.pointerEvents = "";
        // 近いスナップ値へ
        const frac = conf.hVh / 100;
        const snap = nearest(frac, conf.snaps);
        animateTo(el, snap * 100, 180);
        conf.hVh = snap * 100;
    };

    header.addEventListener("pointerdown", onDown, { passive: false });
    window.addEventListener("pointermove", onMove, { passive: false });
    window.addEventListener("pointerup", onUp, { passive: true });
    window.addEventListener("pointercancel", onUp, { passive: true });

    // 端末回転などで vh 再計算
    window.addEventListener("resize", () => {
        // 目視比率を保ったまま（hVh は vh 単位なので再設定だけでOK）
        setHeightVH(el, conf.hVh);
    });

    sheets.set(id, { el, conf });
}

export function snapDockSheet(id, fraction /* 0..1 */) {
    const st = sheets.get(id);
    if (!st) return;
    const vh = clamp01(fraction) * 100;
    animateTo(st.el, vh, 180);
    st.conf.hVh = vh;
}

function animateTo(el, targetVh, ms) {
    el.style.transition = `height ${ms}ms ease`;
    setHeightVH(el, targetVh);
    setTimeout(() => { el.style.transition = ""; }, ms + 20);
}

function setHeightVH(el, vh) {
    el.style.height = `${vh}vh`;
}

function getClientY(e) {
    if (e.touches && e.touches[0]) return e.touches[0].clientY;
    return e.clientY ?? 0;
}

function nearest(x, arr) {
    let best = arr[0], d = Math.abs(x - best);
    for (let i = 1; i < arr.length; i++) {
        const dd = Math.abs(x - arr[i]);
        if (dd < d) { d = dd; best = arr[i]; }
    }
    return best;
}

function clamp(lo, hi, v) { return Math.max(lo, Math.min(hi, v)); }
function clamp01(v) { return clamp(0, 1, v); }

// 現在の高さ(0.0〜1.0)を返す
export function getDockSheetState(id) {
    const st = sheets.get(id);
    if (!st) return 0;
    return st.conf.hVh / 100;
}
