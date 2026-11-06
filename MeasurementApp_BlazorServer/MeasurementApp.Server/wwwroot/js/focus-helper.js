window.focusHelper = {
    focusAndSelectFirstInputInRow: function (rowId) {
        const row = document.getElementById(rowId);
        if (!row) return false;

        const target =
            row.querySelector('input:not([type="hidden"]):not([disabled])') ||
            row.querySelector('textarea:not([disabled])');

        if (!target) return false;

        target.focus({ preventScroll: true });

        if (typeof target.select === 'function') {
            target.select();
        } else if (target.setSelectionRange && typeof target.value === 'string') {
            target.setSelectionRange(0, target.value.length);
        }

        return true;
    }
};
