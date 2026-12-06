(function (root) {
    "use strict";

    const GPS_MAX_AGE_MS = 15000;
    const HEADING_MAX_AGE_MS = 5000;
    const PUBLISH_INTERVAL_MS = 100;
    const GPS_REFRESH_AGE_MS = 8000;
    const GPS_REFRESH_TIMEOUT_MS = 6000;
    const GPS_REFRESH_RETRY_MS = 5000;
    const ROOM_STORAGE_KEY = "atlas.phoneTracker.room.v1";

    function validRoom(value) { return typeof value === "string" && /^[0-9]{4}$/.test(value); }

    function compassHeading(event) {
        // Safari uses deviceorientation and can legitimately report exactly north (0).
        if (Number.isFinite(event.webkitCompassHeading)) {
            if (Number.isFinite(event.webkitCompassAccuracy) && event.webkitCompassAccuracy < 0) return null;
            return ((event.webkitCompassHeading % 360) + 360) % 360;
        }
        // Relative alpha has an arbitrary starting direction, so never present it as north.
        if ((event.absolute === true || event.type === "deviceorientationabsolute") && Number.isFinite(event.alpha)) {
            return ((360 - event.alpha) % 360 + 360) % 360;
        }
        return null;
    }

    class PhoneTracker {
        constructor(environment, config, onChange) {
            this.env = environment;
            this.config = config || {};
            this.onChange = onChange || function () {};
            this.active = false;
            this.trackingGeneration = 0;
            this.room = this.initialRoom();
            this.rememberRoom();
            this.suspended = false;
            this.socket = null;
            this.socketGeneration = 0;
            this.retryTimer = null;
            this.connectTimer = null;
            this.retryAttempt = 0;
            this.watchId = null;
            this.heartbeat = null;
            this.publishTimer = null;
            this.lastPublishedAt = -Infinity;
            this.fix = null;
            this.heading = null;
            this.headingTimestamp = 0;
            this.locationError = "";
            this.locationPermissionDenied = false;
            this.locationRefreshRequest = null;
            this.nextLocationRefreshAt = 0;
            this.compassStatus = "Waiting to start";
            this.connection = "Not connected";
            this.wakeLock = null;
            this.wakeLockPending = false;
            this.wakeStatus = "Available while sharing";
            this.orientationListener = (event) => {
                const heading = compassHeading(event);
                if (!this.active || this.suspended || heading === null) return;
                this.heading = heading;
                this.headingTimestamp = this.now();
                this.publish();
            };
            this.visibilityListener = () => {
                if (!this.active) return;
                if (this.env.document.visibilityState === "visible") {
                    this.resume();
                } else {
                    this.suspend();
                }
                this.render();
            };
            this.networkListener = () => {
                if (!this.active) return;
                if (this.env.navigator.onLine === false) {
                    this.closeSocket();
                    this.connection = "Offline — waiting for network";
                } else {
                    this.retryAttempt = 0;
                    this.connect();
                }
                this.render();
            };
            this.env.document.addEventListener("visibilitychange", this.visibilityListener);
            this.env.addEventListener("online", this.networkListener);
            this.env.addEventListener("offline", this.networkListener);
        }

        now() { return this.env.Date.now(); }

        initialRoom() {
            try {
                const linkedRooms = new URL(this.env.location.href).searchParams.getAll("room");
                if (linkedRooms.length === 1 && validRoom(linkedRooms[0])) return linkedRooms[0];
            } catch (_) { /* A missing or malformed URL cannot select a room. */ }
            try {
                const savedRoom = this.env.localStorage.getItem(ROOM_STORAGE_KEY);
                if (validRoom(savedRoom)) return savedRoom;
            } catch (_) { /* Private browsing can disable storage. */ }
            return this.newRoomCode();
        }

        rememberRoom() {
            this.roomStored = false;
            try {
                this.env.localStorage.setItem(ROOM_STORAGE_KEY, this.room);
                this.roomStored = true;
            }
            catch (_) { /* Pairing still works without persistent storage. */ }
            try {
                const url = new URL(this.env.location.href);
                url.searchParams.set("room", this.room);
                this.env.history.replaceState(null, "", url.href);
            } catch (_) { /* The visible room number remains the fallback. */ }
        }

        pairingLink() {
            try {
                const url = new URL(this.env.location.href);
                if (url.protocol !== "https:" && url.hostname !== "localhost" && url.hostname !== "127.0.0.1") return "";
                url.search = "";
                url.hash = "";
                url.searchParams.set("room", this.room);
                return url.href;
            } catch (_) { return ""; }
        }

        newRoomCode() {
            const bytes = new Uint32Array(1);
            this.env.crypto.getRandomValues(bytes);
            return String(1000 + bytes[0] % 9000);
        }

        validConfig() {
            return typeof this.config.relayHost === "string" &&
                /^[a-z0-9.-]+(?::\d+)?(?:\/[a-z0-9_-]+)*$/i.test(this.config.relayHost) &&
                typeof this.config.publicApiKey === "string" && this.config.publicApiKey.trim().length > 0;
        }

        async start() {
            if (this.active) return;
            if (!this.validConfig()) {
                this.connection = "Tracker configuration missing — contact the project owner";
                this.render();
                return;
            }
            if (!this.env.isSecureContext || !this.env.navigator.geolocation) {
                this.connection = "Location needs an HTTPS page and a supported browser";
                this.render();
                return;
            }
            this.active = true;
            this.suspended = false;
            this.locationError = "";
            this.locationPermissionDenied = false;
            this.nextLocationRefreshAt = 0;
            this.env.addEventListener("deviceorientationabsolute", this.orientationListener, true);
            this.env.addEventListener("deviceorientation", this.orientationListener, true);
            // Invoke permission synchronously from the button click, before any await.
            const permission = this.allowCompass();
            this.startLocationWatch();
            this.heartbeat = this.env.setInterval(() => {
                this.refreshStationaryLocation();
                this.publish();
                this.render();
            }, 1000);
            this.connect();
            this.requestWakeLock();
            this.render();
            await permission;
        }

        startLocationWatch() {
            if (this.watchId !== null) this.env.navigator.geolocation.clearWatch(this.watchId);
            const generation = ++this.trackingGeneration;
            this.watchId = this.env.navigator.geolocation.watchPosition(
                (position) => {
                    if (this.active && !this.suspended && generation === this.trackingGeneration) this.receivePosition(position);
                },
                (error) => {
                    if (this.active && !this.suspended && generation === this.trackingGeneration) this.receiveLocationError(error);
                },
                { enableHighAccuracy: true, maximumAge: 0, timeout: 20000 });
        }

        suspend() {
            if (!this.active || this.suspended) return;
            this.suspended = true;
            ++this.trackingGeneration;
            if (this.watchId !== null) this.env.navigator.geolocation.clearWatch(this.watchId);
            this.watchId = null;
            this.closeSocket();
            this.releaseWakeLock();
            this.fix = null;
            this.heading = null;
            this.headingTimestamp = 0;
            this.render();
        }

        resume() {
            if (!this.active || this.env.document.visibilityState !== "visible") return;
            if (this.suspended) {
                this.suspended = false;
                this.locationError = "";
                this.nextLocationRefreshAt = 0;
                this.compassStatus = "Waiting for a new compass reading";
                this.startLocationWatch();
            }
            this.retryAttempt = 0;
            this.connect();
            this.requestWakeLock();
            this.refreshStationaryLocation();
            this.render();
        }

        async allowCompass() {
            const orientation = this.env.DeviceOrientationEvent;
            if (!orientation) {
                this.compassStatus = "Compass unavailable on this device";
                this.render();
                return;
            }
            try {
                const result = typeof orientation.requestPermission === "function" ?
                    await orientation.requestPermission(true) : "granted";
                this.compassStatus = result === "granted" ? "Waiting for compass reading" :
                    "Compass permission denied — location can still be shared";
            } catch (_) {
                this.compassStatus = "Compass permission unavailable — tap Allow compass to retry";
            }
            this.render();
        }

        receivePosition(position) {
            if (!this.active || this.suspended) return;
            const { latitude, longitude, accuracy } = position.coords;
            const timestamp = position.timestamp;
            if (!Number.isFinite(latitude) || Math.abs(latitude) > 90 ||
                !Number.isFinite(longitude) || Math.abs(longitude) > 180 ||
                !Number.isFinite(accuracy) || accuracy < 0 ||
                !Number.isFinite(timestamp) || timestamp <= 0 || timestamp > this.now() + 30000) return;
            if (this.fix && timestamp < this.fix.timestamp) return;
            this.fix = { lat: latitude, lon: longitude, accuracy, timestamp };
            this.locationError = "";
            this.locationPermissionDenied = false;
            this.publish();
            this.render();
        }

        receiveLocationError(error) {
            this.locationError = error.code === 1 ? "Location permission denied — enable it in browser settings" :
                error.code === 2 ? "Location unavailable — move outdoors or check location settings" :
                    "Waiting for a new location fix";
            if (error.code === 1) {
                this.locationPermissionDenied = true;
                this.fix = null;
            }
            this.render();
        }

        refreshStationaryLocation() {
            const geolocation = this.env.navigator.geolocation;
            const now = this.now();
            if (!this.active || this.env.document.visibilityState !== "visible" || !this.fix ||
                this.locationPermissionDenied || this.locationRefreshRequest ||
                now - this.fix.timestamp < GPS_REFRESH_AGE_MS || now < this.nextLocationRefreshAt ||
                !geolocation || typeof geolocation.getCurrentPosition !== "function") return;

            const request = { generation: this.trackingGeneration, room: this.room };
            this.locationRefreshRequest = request;
            const complete = (position, error) => {
                if (this.locationRefreshRequest !== request) return;
                this.locationRefreshRequest = null;
                if (!this.active || request.generation !== this.trackingGeneration ||
                    request.room !== this.room || this.locationPermissionDenied) return;
                this.nextLocationRefreshAt = this.now() + GPS_REFRESH_RETRY_MS;
                if (error) this.receiveLocationError(error);
                else this.receivePosition(position);
            };
            try {
                geolocation.getCurrentPosition(
                    (position) => complete(position, null),
                    (error) => complete(null, error),
                    { enableHighAccuracy: true, maximumAge: 0, timeout: GPS_REFRESH_TIMEOUT_MS });
            } catch (_) {
                complete(null, { code: 2 });
            }
            // This browser API cannot be cancelled. Keep its slot occupied until completion,
            // even across Stop or room changes; the session checks discard obsolete results.
        }

        payload() {
            if (!this.fix) return null;
            return {
                ...this.fix,
                heading: this.heading === null ? 0 : this.heading,
                headingTimestamp: this.headingTimestamp,
                headingValid: this.heading !== null && this.now() - this.headingTimestamp <= HEADING_MAX_AGE_MS
            };
        }

        publish() {
            if (!this.active || this.suspended || this.env.document.visibilityState !== "visible" ||
                !this.socket || this.socket.readyState !== 1) return;
            const payload = this.payload();
            if (!payload) return;
            const now = this.now();
            const elapsed = now - this.lastPublishedAt;
            if (elapsed >= 0 && elapsed < PUBLISH_INTERVAL_MS) {
                if (this.publishTimer === null) {
                    const generation = this.socketGeneration;
                    const timer = this.env.setTimeout(() => {
                        if (this.publishTimer !== timer) return;
                        this.publishTimer = null;
                        if (generation === this.socketGeneration) this.publish();
                    }, PUBLISH_INTERVAL_MS - elapsed);
                    this.publishTimer = timer;
                }
                return;
            }
            this.clearPublishTimer();
            try {
                this.socket.send(JSON.stringify(payload));
                this.lastPublishedAt = now;
            }
            catch (_) { this.reconnect(); }
        }

        clearPublishTimer() {
            if (this.publishTimer !== null) this.env.clearTimeout(this.publishTimer);
            this.publishTimer = null;
        }

        connect() {
            if (!this.active || this.suspended || this.env.document.visibilityState !== "visible") return;
            if (this.env.navigator.onLine === false) {
                this.connection = "Offline — waiting for network";
                this.render();
                return;
            }
            if (this.socket && (this.socket.readyState === 0 || this.socket.readyState === 1)) return;
            this.clearRetry();
            const generation = ++this.socketGeneration;
            this.connection = "Connecting to relay…";
            this.render();
            let socket;
            try {
                const url = `wss://${this.config.relayHost}/${this.room}?api_key=${encodeURIComponent(this.config.publicApiKey)}&notify_self=0`;
                socket = this.socket = new this.env.WebSocket(url);
            } catch (_) {
                this.scheduleRetry();
                return;
            }
            const isCurrent = () => this.active && generation === this.socketGeneration && this.socket === socket;
            this.connectTimer = this.env.setTimeout(() => {
                if (isCurrent() && socket.readyState !== 1) {
                    this.closeSocket();
                    this.scheduleRetry();
                }
            }, 12000);
            socket.onopen = () => {
                if (!isCurrent()) return;
                this.clearConnectTimer();
                this.retryAttempt = 0;
                this.connection = "Connected to relay — enter this room in your headset";
                this.publish();
                this.render();
            };
            socket.onclose = () => {
                if (!isCurrent()) return;
                this.closeSocket();
                this.scheduleRetry();
            };
            socket.onerror = () => {
                if (!isCurrent()) return;
                this.closeSocket();
                this.scheduleRetry();
            };
        }

        scheduleRetry() {
            if (!this.active) return;
            this.clearRetry();
            const seconds = Math.min(30, Math.pow(2, this.retryAttempt++));
            this.connection = `Connection interrupted — retrying in ${seconds}s`;
            this.retryTimer = this.env.setTimeout(() => { this.retryTimer = null; this.connect(); }, seconds * 1000);
            this.render();
        }

        clearRetry() {
            if (this.retryTimer !== null) this.env.clearTimeout(this.retryTimer);
            this.retryTimer = null;
        }

        clearConnectTimer() {
            if (this.connectTimer !== null) this.env.clearTimeout(this.connectTimer);
            this.connectTimer = null;
        }

        closeSocket() {
            ++this.socketGeneration;
            this.clearPublishTimer();
            this.lastPublishedAt = -Infinity;
            this.clearRetry();
            this.clearConnectTimer();
            const old = this.socket;
            this.socket = null;
            if (old) {
                old.onopen = old.onclose = old.onerror = null;
                try { old.close(); } catch (_) { /* Already closed. */ }
            }
        }

        reconnect() {
            this.closeSocket();
            this.connect();
        }

        resetRoom() {
            const previous = this.room;
            let room;
            do { room = this.newRoomCode(); } while (room === previous);
            this.joinRoom(room);
        }

        joinRoom(room) {
            if (!validRoom(room)) return false;
            if (room === this.room) return true;
            this.closeSocket();
            this.room = room;
            this.rememberRoom();
            this.retryAttempt = 0;
            this.connect();
            this.render();
            return true;
        }

        async requestWakeLock() {
            if (!this.active || this.env.document.visibilityState !== "visible" ||
                this.wakeLock || this.wakeLockPending) return;
            if (!this.env.navigator.wakeLock) {
                this.wakeStatus = "Not supported — keep the phone unlocked";
                this.render();
                return;
            }
            const generation = this.trackingGeneration;
            this.wakeLockPending = true;
            this.wakeStatus = "Requesting screen awake…";
            try {
                const lock = await this.env.navigator.wakeLock.request("screen");
                if (!this.active || this.suspended || generation !== this.trackingGeneration ||
                    this.env.document.visibilityState !== "visible") { await lock.release(); return; }
                this.wakeLock = lock;
                this.wakeStatus = "Screen kept awake while this page is visible";
                lock.addEventListener("release", () => {
                    if (this.wakeLock !== lock) return;
                    this.wakeLock = null;
                    this.wakeStatus = "Screen awake released — tap Keep screen awake";
                    this.render();
                });
            } catch (_) {
                this.wakeStatus = "Screen awake unavailable — keep the phone unlocked";
            } finally {
                this.wakeLockPending = false;
                this.render();
                // A request issued before hiding/stopping cannot hold the new session's lock.
                if (generation !== this.trackingGeneration && this.active && !this.suspended &&
                    this.env.document.visibilityState === "visible") this.requestWakeLock();
            }
        }

        releaseWakeLock() {
            const lock = this.wakeLock;
            this.wakeLock = null;
            this.wakeStatus = "Keep the phone unlocked and this page visible";
            if (lock) Promise.resolve(lock.release()).catch(() => {});
        }

        stop() {
            this.active = false;
            this.suspended = false;
            ++this.trackingGeneration;
            this.closeSocket();
            if (this.watchId !== null) this.env.navigator.geolocation.clearWatch(this.watchId);
            this.watchId = null;
            if (this.heartbeat !== null) this.env.clearInterval(this.heartbeat);
            this.heartbeat = null;
            this.env.removeEventListener("deviceorientationabsolute", this.orientationListener, true);
            this.env.removeEventListener("deviceorientation", this.orientationListener, true);
            this.releaseWakeLock();
            this.fix = null;
            this.heading = null;
            this.headingTimestamp = 0;
            this.locationError = "";
            this.compassStatus = "Sharing stopped";
            this.connection = "Sharing stopped";
            this.render();
        }

        render() {
            const age = this.fix ? Math.max(0, this.now() - this.fix.timestamp) : 0;
            const headingFresh = this.heading !== null && this.now() - this.headingTimestamp <= HEADING_MAX_AGE_MS;
            let location = this.locationError || (this.active ? "Waiting for location permission and GPS" : "Not sharing");
            if (this.fix && !this.locationError) location = age > GPS_MAX_AGE_MS ?
                `Location is stale (${Math.floor(age / 1000)}s old) — keep this page visible` :
                `Location available · accuracy ±${Math.round(this.fix.accuracy)} m`;
            this.onChange({
                room: this.room, active: this.active,
                roomStored: this.roomStored,
                pairingLink: this.pairingLink(),
                wake: this.active ? this.wakeStatus : "Starts when you share location",
                needsWake: this.active && !this.suspended && !this.wakeLock && !this.wakeLockPending &&
                    !!this.env.navigator.wakeLock,
                connection: this.active && this.env.document.visibilityState !== "visible" ?
                    "Page hidden — phone may pause updates" : this.connection,
                location,
                heading: headingFresh ? `${Math.round(this.heading)}° · follows the phone` :
                    this.heading !== null ? "Compass is stale — keep this page visible" : this.compassStatus,
                needsCompass: this.active && !headingFresh
            });
        }
    }

    if (typeof module !== "undefined" && module.exports) module.exports = { PhoneTracker, compassHeading, validRoom };
    else root.PhoneTracker = PhoneTracker;
})(typeof window !== "undefined" ? window : globalThis);
