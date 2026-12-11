const caseSheetSaveHandlers = new WeakMap();

export function attachCaseSheetSaveShortcut(element, dotNetReference) {
    if (!element) {
        return;
    }

    detachCaseSheetSaveShortcut(element);

    const handler = event => {
        if (element.dataset.saveShortcut !== "enabled" ||
            !(event.ctrlKey || event.metaKey) ||
            event.shiftKey ||
            (event.key || "").toLowerCase() !== "s") {
            return;
        }

        event.preventDefault();
        event.stopPropagation();
        dotNetReference.invokeMethodAsync("SaveCaseSheetFromKeyboardAsync")
            .catch(error => console.error("Could not save using the keyboard shortcut.", error));
    };

    element.addEventListener("keydown", handler);
    caseSheetSaveHandlers.set(element, handler);
}

export function detachCaseSheetSaveShortcut(element) {
    const handler = element ? caseSheetSaveHandlers.get(element) : null;
    if (handler) {
        element.removeEventListener("keydown", handler);
        caseSheetSaveHandlers.delete(element);
    }
}

export function focusNextManeInput(element, itemSno, digitIndex) {
    const row = element?.querySelector(`tr[data-prescription-sno="${itemSno}"]`);
    const inputs = row?.querySelectorAll(".prescription-mane-digit");
    const nextInput = inputs?.[digitIndex + 1];

    if (nextInput) {
        nextInput.focus();
        return;
    }

    row?.querySelector(".col-prescription-time input")?.focus();
}
