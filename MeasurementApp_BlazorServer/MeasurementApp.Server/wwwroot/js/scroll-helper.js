
// scrollElement 内で子(id)の位置までスクロールする
export function ScrollId(scrollElement, id, offset = 0) {
    const snScroll = document.getElementById(scrollElement);
    const targetSn = document.getElementById(id.toString());
    if (targetSn) {
        const snScrollTop = snScroll.getBoundingClientRect().top;
        const snTop = targetSn.getBoundingClientRect().top;
        const moveTop = snTop - snScrollTop + snScroll.scrollTop + offset;
        snScroll.scrollTo({
            top: moveTop,
        });
    }
};
