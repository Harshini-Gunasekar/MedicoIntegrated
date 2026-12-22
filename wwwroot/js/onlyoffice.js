window.onlyOfficeEditor = (() => {
    const editors = new Map();
    const apiLoads = new Map();

    function loadApi(apiUrl) {
        if (window.DocsAPI) return Promise.resolve();
        if (apiLoads.has(apiUrl)) return apiLoads.get(apiUrl);

        const loading = new Promise((resolve, reject) => {
            const script = document.createElement("script");
            script.src = apiUrl;
            script.onload = () => window.DocsAPI ? resolve() : reject(new Error("ONLYOFFICE API did not initialize."));
            script.onerror = () => reject(new Error("Failed to load ONLYOFFICE API."));
            document.head.appendChild(script);
        });
        apiLoads.set(apiUrl, loading);
        loading.catch(() => {
            if (apiLoads.get(apiUrl) === loading) apiLoads.delete(apiUrl);
        });
        return loading;
    }

    function requestDownload(entry, fileType) {
        if (!entry.editor) return Promise.reject(new Error("ONLYOFFICE editor is not ready."));
        const request = entry.downloadChain.then(() => new Promise((resolve, reject) => {
            if (!entry.editor) {
                reject(new Error("ONLYOFFICE editor was closed."));
                return;
            }
            const timeout = window.setTimeout(() => {
                const index = entry.downloads.findIndex(item => item.resolve === resolve);
                if (index >= 0) entry.downloads.splice(index, 1);
                reject(new Error("ONLYOFFICE did not return the edited document."));
            }, 45000);

            entry.downloads.push({
                resolve: url => {
                    window.clearTimeout(timeout);
                    resolve(url);
                },
                reject: error => {
                    window.clearTimeout(timeout);
                    reject(error);
                }
            });

            try {
                entry.editor.downloadAs(fileType);
            } catch (error) {
                const item = entry.downloads.pop();
                if (item) item.reject(error);
            }
        }));
        entry.downloadChain = request.catch(() => undefined);
        return request;
    }

    function startCheckpoint(entry) {
        if (!entry.reference || !entry.draftEnabled) return;
        entry.checkpointTimer = window.setInterval(async () => {
            if (!entry.dirty || entry.checkpointInProgress) return;
            entry.checkpointInProgress = true;
            try {
                const url = await requestDownload(entry, entry.fileType);
                await entry.reference.invokeMethodAsync("Checkpoint", url);
            } catch (error) {
                console.warn("ONLYOFFICE temporary draft checkpoint failed.", error);
            } finally {
                entry.checkpointInProgress = false;
            }
        }, 30000);
    }

    function destroyEntry(elementId) {
        const entry = editors.get(elementId);
        if (!entry) return;
        if (entry.checkpointTimer) window.clearInterval(entry.checkpointTimer);
        for (const download of entry.downloads) {
            download.reject(new Error("The document editor was closed."));
        }
        entry.downloads.length = 0;
        if (entry.editor) entry.editor.destroyEditor();
        editors.delete(elementId);
    }

    return {
        open: async function (elementId, apiUrl, config, reference, draftEnabled) {
            const container = document.getElementById(elementId);
            if (!container) throw new Error("ONLYOFFICE container was not found.");

            destroyEntry(elementId);
            await loadApi(apiUrl);

            const extension = (config.document.fileType || "docx").toLowerCase();
            let resolveReady;
            let rejectReady;
            const ready = new Promise((resolve, reject) => {
                resolveReady = resolve;
                rejectReady = reject;
            });
            const entry = {
                editor: null,
                reference,
                draftEnabled,
                fileType: extension,
                dirty: false,
                downloads: [],
                downloadChain: Promise.resolve(),
                checkpointTimer: null,
                checkpointInProgress: false,
                resolveReady,
                rejectReady
            };
            editors.set(elementId, entry);
            container.style.width = "100%";
            container.style.height = "100%";

            const editorConfig = {
                ...config,
                width: "100%",
                height: "100%",
                events: {
                    ...(config.events || {}),
                    onDocumentReady: event => {
                        if (typeof config.events?.onDocumentReady === "function") config.events.onDocumentReady(event);
                        entry.ready = true;
                        entry.resolveReady();
                        startCheckpoint(entry);
                    },
                    onDocumentStateChange: event => {
                        if (event?.data) entry.dirty = true;
                        if (event?.data && entry.reference) {
                            entry.reference.invokeMethodAsync("Changed").catch(error =>
                                console.warn("Could not update ONLYOFFICE document state.", error));
                        }
                        if (typeof config.events?.onDocumentStateChange === "function") config.events.onDocumentStateChange(event);
                    },
                    onDownloadAs: event => {
                        const download = entry.downloads.shift();
                        if (!download) return;
                        if (event?.data?.url) download.resolve(event.data.url);
                        else download.reject(new Error("ONLYOFFICE returned an empty download URL."));
                        if (typeof config.events?.onDownloadAs === "function") config.events.onDownloadAs(event);
                    },
                    onError: event => {
                        if (entry.editor && !entry.ready) {
                            entry.ready = true;
                            entry.rejectReady(new Error(`ONLYOFFICE error ${event?.data?.errorCode ?? ""}.`));
                        }
                        if (typeof config.events?.onError === "function") config.events.onError(event);
                    }
                }
            };
            entry.editor = new window.DocsAPI.DocEditor(elementId, editorConfig);
            await Promise.race([
                ready,
                new Promise((_, reject) => window.setTimeout(() => reject(new Error("ONLYOFFICE document loading timed out.")), 90000))
            ]);
        },

        exportFile: async function (elementId, fileType) {
            const entry = editors.get(elementId);
            if (!entry) throw new Error("ONLYOFFICE editor was not found.");
            return await requestDownload(entry, fileType || entry.fileType);
        },

        dirty: function (elementId) {
            return !!editors.get(elementId)?.dirty;
        },

        saved: function (elementId) {
            const entry = editors.get(elementId);
            if (entry) entry.dirty = false;
        },

        destroy: function (elementId) {
            if (elementId) {
                destroyEntry(elementId);
                return;
            }
            for (const id of editors.keys()) destroyEntry(id);
        },

        downloadBytes: function (fileName, base64, contentType) {
            const binary = atob(base64);
            const bytes = new Uint8Array(binary.length);
            for (let i = 0; i < binary.length; i++) bytes[i] = binary.charCodeAt(i);
            const blob = new Blob([bytes], { type: contentType || "application/octet-stream" });
            const url = URL.createObjectURL(blob);
            const link = document.createElement("a");
            link.href = url;
            link.download = fileName || "Document.docx";
            document.body.appendChild(link);
            link.click();
            link.remove();
            window.setTimeout(() => URL.revokeObjectURL(url), 1000);
        }
    };
})();
