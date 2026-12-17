
window.onlyOfficeEditor = {
    editor: null,

    open: function (elementId, apiUrl, config) {
        const container = document.getElementById(elementId);

        if (!container) {
            console.error("ONLYOFFICE container not found:", elementId);
            return;
        }

        const initialize = () => {

            // Destroy previous editor
            if (this.editor) {
                this.editor.destroyEditor();
                this.editor = null;
            }

            // Set dynamic container dimensions
            container.style.width = "100%";
            container.style.height = "100%";

            this.editor = new DocsAPI.DocEditor(
                elementId,
                {
                    ...config,
                    width: "100%",
                    height: "100%"
                }
            );
        };

        if (window.DocsAPI) {
            initialize();
            return;
        }

        // Load ONLYOFFICE API script
        const script = document.createElement("script");
        script.src = apiUrl;

        script.onload = initialize;

        script.onerror = () => {
            console.error("Failed to load ONLYOFFICE API:", apiUrl);
        };

        document.head.appendChild(script);
    },

    destroy: function () {
        if (this.editor) {
            this.editor.destroyEditor();
            this.editor = null;
        }
    }
};
