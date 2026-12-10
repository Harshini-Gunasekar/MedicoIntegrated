const saveShortcutHandlers = new WeakMap();

export function attachSaveShortcut(element, dotNetReference) {
    if (!element) {
        return;
    }

    detachSaveShortcut(element);

    const handler = event => {
        if (element.dataset.saveShortcut !== "enabled" ||
            !(event.ctrlKey || event.metaKey) ||
            event.shiftKey ||
            (event.key || "").toLowerCase() !== "s") {
            return;
        }

        event.preventDefault();
        event.stopPropagation();
        dotNetReference.invokeMethodAsync("SaveFromKeyboardAsync")
            .catch(error => console.error("Could not save vitals using the keyboard shortcut.", error));
    };

    element.addEventListener("keydown", handler);
    saveShortcutHandlers.set(element, handler);
}

export function detachSaveShortcut(element) {
    const handler = element ? saveShortcutHandlers.get(element) : null;
    if (handler) {
        element.removeEventListener("keydown", handler);
        saveShortcutHandlers.delete(element);
    }
}
