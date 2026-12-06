(function () {
    "use strict";
    const element = (id) => document.getElementById(id);
    let shownRoom = null;
    const tracker = new window.PhoneTracker(window, window.PHONE_TRACKER_CONFIG, (state) => {
        element("room").textContent = state.room;
        element("connection").textContent = state.connection;
        element("location").textContent = state.location;
        element("heading").textContent = state.heading;
        element("wake").textContent = state.wake;
        element("wake-retry").hidden = !state.needsWake;
        element("start").hidden = state.active;
        element("compass").hidden = !state.needsCompass;
        element("reconnect").disabled = !state.active;
        element("stop").disabled = !state.active;
        if (shownRoom !== state.room) {
            shownRoom = state.room;
            element("room-input").value = state.room;
            element("room-link").value = state.pairingLink;
            element("copy-link").disabled = !state.pairingLink;
            element("room-feedback").textContent = state.roomStored ?
                "Room remembered for next time. Sharing starts only when you tap Start." :
                "Browser storage is unavailable. Bookmark the room link to reuse this room.";
            element("qrcode").replaceChildren();
            if (typeof window.QRCode === "function") new window.QRCode(element("qrcode"), {
                text: state.room, width: 180, height: 180, correctLevel: window.QRCode.CorrectLevel.H
            });
        }
    });
    element("start").addEventListener("click", () => tracker.start());
    element("compass").addEventListener("click", () => tracker.allowCompass());
    element("reconnect").addEventListener("click", () => tracker.reconnect());
    element("reset").addEventListener("click", () => tracker.resetRoom());
    element("stop").addEventListener("click", () => tracker.stop());
    element("wake-retry").addEventListener("click", () => tracker.requestWakeLock());
    element("join-room").addEventListener("submit", (event) => {
        event.preventDefault();
        if (!tracker.joinRoom(element("room-input").value.trim())) {
            element("room-feedback").textContent = "Enter exactly four digits, such as 1234.";
            return;
        }
        element("room-feedback").textContent = "Room selected. Use the same number in the headset.";
    });
    element("copy-link").addEventListener("click", async () => {
        const link = tracker.pairingLink();
        try {
            await navigator.clipboard.writeText(link);
            element("room-feedback").textContent = "Room link copied. Bookmark it or add it to your home screen.";
        } catch (_) {
            element("room-link").focus();
            element("room-link").select();
            element("room-feedback").textContent = "Copy the selected room link, then bookmark it or add it to your home screen.";
        }
    });
    window.addEventListener("pagehide", () => tracker.suspend());
    window.addEventListener("pageshow", () => tracker.resume());
    tracker.render();
})();
