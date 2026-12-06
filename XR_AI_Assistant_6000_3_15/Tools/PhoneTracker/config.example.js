// Copy to config.js at deployment time. Never put a privileged API secret here.
// This configuration is visible to every visitor of the published page.
window.PHONE_TRACKER_CONFIG = Object.freeze({
    relayHost: "", // Same PieSocket host/path as the Unity configuration, without wss://.
    publicApiKey: "" // Browser-publishable client key only; never the PieSocket API secret.
});
