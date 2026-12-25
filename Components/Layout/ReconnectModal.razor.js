
// ReconnectModal.razor.js
// Production-oriented Blazor Server reconnection handler
// Uses lightweight health endpoint instead of favicon polling.

const reconnectModal = document.getElementById("components-reconnect-modal");
const retryButton = document.getElementById("components-reconnect-button");
const reloadButton = document.getElementById("components-reload-button");
const resumeButton = document.getElementById("components-resume-button");

// Configuration
const HEALTH_URL = "/health/ping";
const MAX_ATTEMPTS_BEFORE_RELOAD = 3;
const MAX_BACKOFF_MS = 5000;
const HEALTH_TIMEOUT_MS = 5000;
const WAKE_THRESHOLD_MS = 3000;

// State
let reconnectShowTimeout = null;
let reconnectRetryTimeout = null;
let retryAttempt = 0;
let isReconnecting = false;
let isCheckingHealth = false;
let lastHeartbeatTime = Date.now();
let tabHiddenTimestamp = 0;

// --------------------------------------------------
// Event handlers
// --------------------------------------------------

if (reconnectModal) {
    reconnectModal.addEventListener(
        "components-reconnect-state-changed",
        handleReconnectStateChanged
    );
}

if (retryButton) {
    retryButton.addEventListener("click", retry);
}

if (reloadButton) {
    reloadButton.addEventListener("click", () => {
        window.location.reload();
    });
}

if (resumeButton) {
    resumeButton.addEventListener("click", resume);
}

// --------------------------------------------------
// Utility functions
// --------------------------------------------------

function getBackoffDelay() {
    return Math.min(
        1000 * Math.pow(2, retryAttempt),
        MAX_BACKOFF_MS
    );
}

function clearReconnectTimers() {
    clearTimeout(reconnectShowTimeout);
    clearTimeout(reconnectRetryTimeout);

    reconnectShowTimeout = null;
    reconnectRetryTimeout = null;
}

function closeReconnectModal() {
    if (reconnectModal && reconnectModal.open) {
        try {
            reconnectModal.close();
        } catch (e) {
            console.warn("[Medico Reconnect] Modal close error:", e);
        }
    }
}

function showReconnectModal() {
    if (reconnectModal && !reconnectModal.open) {
        try {
            reconnectModal.showModal();
        } catch (e) {
            console.warn("[Medico Reconnect] Modal display error:", e);
        }
    }
}

// --------------------------------------------------
// Lightweight server health check
// --------------------------------------------------

async function checkServerHealth() {
    const controller = new AbortController();

    const timeout = setTimeout(() => {
        controller.abort();
    }, HEALTH_TIMEOUT_MS);

    try {
        const response = await fetch(
            HEALTH_URL + "?t=" + Date.now(),
            {
                method: "GET",
                cache: "no-store",
                credentials: "same-origin",
                signal: controller.signal,
                headers: {
                    "Accept": "application/json"
                }
            }
        );

        return response.status === 204;
    } catch (error) {
        return false;
    } finally {
        clearTimeout(timeout);
    }
}

// --------------------------------------------------
// Automatic retry
// --------------------------------------------------

function scheduleSilentRetry() {
    if (reconnectRetryTimeout) {
        clearTimeout(reconnectRetryTimeout);
    }

    if (retryAttempt >= MAX_ATTEMPTS_BEFORE_RELOAD) {
        checkServerAndReload();
        return;
    }

    const delay = getBackoffDelay();

    reconnectRetryTimeout = setTimeout(async () => {
        retryAttempt++;
        await silentReconnect();
    }, delay);
}

// --------------------------------------------------
// Server availability and page reload
// --------------------------------------------------

async function checkServerAndReload() {
    const serverAvailable = await checkServerHealth();

    if (serverAvailable) {
        window.location.reload();
        return;
    }

    clearTimeout(reconnectRetryTimeout);

    reconnectRetryTimeout = setTimeout(
        checkServerAndReload,
        2000
    );
}

// --------------------------------------------------
// Silent Blazor reconnect
// --------------------------------------------------

async function silentReconnect() {
    if (isReconnecting) {
        return;
    }

    isReconnecting = true;

    try {
        if (
            window.Blazor &&
            typeof window.Blazor.reconnect === "function"
        ) {
            const successful = await window.Blazor.reconnect();

            if (successful) {
                retryAttempt = 0;
                clearReconnectTimers();
                closeReconnectModal();
                return;
            }

            // Circuit no longer exists on the server.
            console.warn(
                "[Medico Reconnect] Circuit rejected. Reloading page."
            );

            window.location.reload();
            return;
        }

        if (
            window.Blazor &&
            typeof window.Blazor.resumeCircuit === "function"
        ) {
            const resumeSuccessful =
                await window.Blazor.resumeCircuit();

            if (resumeSuccessful) {
                retryAttempt = 0;
                clearReconnectTimers();
                closeReconnectModal();
                return;
            }
        }

        scheduleSilentRetry();

    } catch (error) {
        console.warn(
            "[Medico Reconnect] Reconnection attempt failed:",
            error
        );

        scheduleSilentRetry();

    } finally {
        isReconnecting = false;
    }
}

// --------------------------------------------------
// Blazor reconnect state changes
// --------------------------------------------------

function handleReconnectStateChanged(event) {
    const state = event.detail.state;

    if (state === "show") {
        clearTimeout(reconnectShowTimeout);

        reconnectShowTimeout = setTimeout(() => {
            showReconnectModal();
        }, 1500);

        scheduleSilentRetry();

    } else if (state === "retrying") {
        showReconnectModal();
        scheduleSilentRetry();

    } else if (state === "hide") {
        clearReconnectTimers();

        retryAttempt = 0;
        isReconnecting = false;

        closeReconnectModal();

    } else if (state === "failed") {
        clearTimeout(reconnectShowTimeout);

        showReconnectModal();
        scheduleSilentRetry();

    } else if (state === "rejected") {
        clearReconnectTimers();

        window.location.reload();
    }
}

// --------------------------------------------------
// Manual retry
// --------------------------------------------------

async function retry() {
    if (retryButton) {
        retryButton.disabled = true;
        retryButton.innerText = "Reconnecting...";
    }

    retryAttempt = 0;

    try {
        if (
            window.Blazor &&
            typeof window.Blazor.reconnect === "function"
        ) {
            const successful = await window.Blazor.reconnect();

            if (successful) {
                clearReconnectTimers();
                closeReconnectModal();

                return;
            }
        }
    } catch (error) {
        console.warn(
            "[Medico Reconnect] Manual retry failed:",
            error
        );
    }

    window.location.reload();
}

// --------------------------------------------------
// Resume existing Blazor circuit
// --------------------------------------------------

async function resume() {
    try {
        if (
            window.Blazor &&
            typeof window.Blazor.resumeCircuit === "function"
        ) {
            const successful = await window.Blazor.resumeCircuit();

            if (successful) {
                retryAttempt = 0;
                clearReconnectTimers();
                closeReconnectModal();

                return;
            }
        }
    } catch (error) {
        console.warn(
            "[Medico Reconnect] Resume failed:",
            error
        );
    }

    await retry();
}

// --------------------------------------------------
// Device wake / tab resume handling
// --------------------------------------------------

async function handleTabOrWakeResume(elapsedMs) {
    if (isCheckingHealth) {
        return;
    }

    const isModalOpen =
        reconnectModal && reconnectModal.open;

    const isModalShownClass =
        reconnectModal && (
            reconnectModal.classList.contains(
                "components-reconnect-show"
            ) ||
            reconnectModal.classList.contains(
                "components-reconnect-retrying"
            ) ||
            reconnectModal.classList.contains(
                "components-reconnect-failed"
            ) ||
            reconnectModal.classList.contains(
                "components-reconnect-rejected"
            )
        );

    // Ignore short focus changes when connection is healthy.
    if (
        !isModalOpen &&
        !isModalShownClass &&
        elapsedMs < WAKE_THRESHOLD_MS
    ) {
        return;
    }

    isCheckingHealth = true;

    try {
        // Step 1: Check server using a lightweight endpoint.
        const serverAvailable = await checkServerHealth();

        if (!serverAvailable) {
            scheduleSilentRetry();
            return;
        }

        // Step 2: Restore existing Blazor circuit.
        if (
            window.Blazor &&
            typeof window.Blazor.reconnect === "function"
        ) {
            const reconnected = await window.Blazor.reconnect();

            if (reconnected) {
                retryAttempt = 0;
                clearReconnectTimers();
                closeReconnectModal();

                return;
            }

            console.warn(
                "[Medico Reconnect] Circuit expired. Reloading."
            );

            window.location.reload();
            return;
        }

        // Step 3: Try circuit resume if supported.
        if (
            window.Blazor &&
            typeof window.Blazor.resumeCircuit === "function"
        ) {
            const resumed = await window.Blazor.resumeCircuit();

            if (resumed) {
                retryAttempt = 0;
                clearReconnectTimers();
                closeReconnectModal();

                return;
            }
        }

        scheduleSilentRetry();

    } catch (error) {
        console.warn(
            "[Medico Reconnect] Wake resume error:",
            error
        );

        if (
            elapsedMs > 5000 ||
            isModalOpen ||
            isModalShownClass
        ) {
            scheduleSilentRetry();
        }

    } finally {
        isCheckingHealth = false;
    }
}

// --------------------------------------------------
// Tab visibility detection
// --------------------------------------------------

document.addEventListener("visibilitychange", async () => {
    if (document.visibilityState === "hidden") {
        tabHiddenTimestamp = Date.now();

    } else if (document.visibilityState === "visible") {
        const awayTime = tabHiddenTimestamp > 0
            ? Date.now() - tabHiddenTimestamp
            : 0;

        tabHiddenTimestamp = 0;

        await handleTabOrWakeResume(awayTime);
    }
});

// --------------------------------------------------
// Window focus and pageshow
// --------------------------------------------------

window.addEventListener("focus", async () => {
    if (document.visibilityState === "visible") {
        await handleTabOrWakeResume(0);
    }
});

window.addEventListener("pageshow", async () => {
    if (document.visibilityState === "visible") {
        await handleTabOrWakeResume(0);
    }
});

// --------------------------------------------------
// Network restored
// --------------------------------------------------

window.addEventListener("online", async () => {
    retryAttempt = 0;
    await silentReconnect();
});

// --------------------------------------------------
// Wake-from-sleep detection
// --------------------------------------------------

// Local browser timer only.
// No HTTP request is sent by this heartbeat.

setInterval(async () => {
    const now = Date.now();
    const gap = now - lastHeartbeatTime;

    lastHeartbeatTime = now;

    if (
        gap > 6000 &&
        document.visibilityState === "visible"
    ) {
        console.log(
            `[Medico Reconnect] Wake detected: ${Math.round(gap / 1000)} seconds`
        );

        await handleTabOrWakeResume(gap);
    }
}, 2500);
