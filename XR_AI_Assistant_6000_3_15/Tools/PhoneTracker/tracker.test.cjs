"use strict";
const test = require("node:test");
const assert = require("node:assert/strict");
const { PhoneTracker, compassHeading } = require("./tracker.js");

function fixture(configure) {
    let now = 1800000000000;
    let serial = 0;
    let random = 0;
    const listeners = new Map();
    const timeouts = new Map();
    const intervals = new Map();
    const sockets = [];
    const states = [];
    const refreshes = [];
    const storage = new Map();
    const watches = [];
    const clearedWatches = [];
    let positionCallback;
    let positionError;
    const env = {
        isSecureContext: true,
        Date: { now: () => now },
        crypto: { getRandomValues: (array) => { array[0] = ++random; } },
        location: { href: "https://example.invalid/tracker/" },
        history: { replaceState: (_state, _title, href) => { env.location.href = href; } },
        localStorage: { getItem: (key) => storage.get(key), setItem: (key, value) => storage.set(key, value) },
        navigator: {
            onLine: true,
            geolocation: {
                watchPosition: (success, error) => {
                    positionCallback = success; positionError = error; watches.push({ success, error }); return watches.length;
                },
                clearWatch: (id) => clearedWatches.push(id)
            }
        },
        document: {
            visibilityState: "visible",
            addEventListener: (name, listener) => listeners.set(name, listener)
        },
        addEventListener: (name, listener) => listeners.set(name, listener),
        removeEventListener: (name) => listeners.delete(name),
        DeviceOrientationEvent: {},
        setTimeout: (fn, delay) => { const id = ++serial; timeouts.set(id, { fn, delay }); return id; },
        clearTimeout: (id) => timeouts.delete(id),
        setInterval: (fn) => { const id = ++serial; intervals.set(id, fn); return id; },
        clearInterval: (id) => intervals.delete(id),
        WebSocket: class {
            constructor(url) { this.url = url; this.readyState = 0; this.sent = []; sockets.push(this); }
            send(payload) { this.sent.push(JSON.parse(payload)); }
            close() { this.readyState = 3; if (this.onclose) this.onclose(); }
            open() { this.readyState = 1; this.onopen(); }
        }
    };
    if (configure) configure(env, storage);
    const tracker = new PhoneTracker(env, { relayHost: "example.invalid/v3", publicApiKey: "test-public-key" }, (state) => states.push(state));
    return {
        env, tracker, sockets, states, listeners, timeouts, intervals, refreshes, storage, watches, clearedWatches,
        enableLocationRefresh: () => {
            env.navigator.geolocation.getCurrentPosition = (success, error, options) => {
                refreshes.push({ success, error, options });
            };
        },
        advance: (ms) => { now += ms; },
        position: (overrides) => positionCallback({ coords: { latitude: 40, longitude: -88, accuracy: 5 }, timestamp: now, ...overrides }),
        error: (code) => positionError({ code }),
        capturePositionCallback: () => positionCallback,
        tick: () => { for (const fn of intervals.values()) fn(); },
        runTimeout: (id) => {
            const timer = timeouts.get(id);
            assert.ok(timer, "Expected a pending timeout");
            timeouts.delete(id);
            timer.fn();
        },
        event: (name, event = {}) => listeners.get(name)(event)
    };
}

test("Safari north is valid; relative alpha and failed calibration are not north", () => {
    assert.equal(compassHeading({ webkitCompassHeading: 0, webkitCompassAccuracy: 5 }), 0);
    assert.equal(compassHeading({ type: "deviceorientation", alpha: 120, absolute: false }), null);
    assert.equal(compassHeading({ type: "deviceorientationabsolute", alpha: 120 }), 240);
    assert.equal(compassHeading({ webkitCompassHeading: 90, webkitCompassAccuracy: -1 }), null);
});

test("heading-only changes preserve the original GPS timestamp", async () => {
    const f = fixture();
    await f.tracker.start();
    f.sockets[0].open();
    f.position();
    const originalTimestamp = f.sockets[0].sent.at(-1).timestamp;
    f.advance(1000);
    f.event("deviceorientation", { webkitCompassHeading: 0 });
    f.tick();
    assert.equal(f.sockets[0].sent.at(-1).heading, 0);
    assert.equal(f.sockets[0].sent.at(-1).headingValid, true);
    f.advance(1000);
    f.event("deviceorientation", { webkitCompassHeading: 65 });
    f.tick();
    const payload = f.sockets[0].sent.at(-1);
    assert.equal(payload.heading, 65);
    assert.equal(payload.timestamp, originalTimestamp);
    assert.equal(payload.headingTimestamp, originalTimestamp + 2000);
});

test("turning to north publishes immediately without waiting for GPS or heartbeat", async () => {
    const f = fixture();
    await f.tracker.start();
    f.sockets[0].open();
    f.position();
    const originalTimestamp = f.sockets[0].sent[0].timestamp;
    f.advance(100);
    f.event("deviceorientation", { webkitCompassHeading: 0 });
    assert.equal(f.sockets[0].sent.length, 2);
    const payload = f.sockets[0].sent.at(-1);
    assert.equal(payload.heading, 0);
    assert.equal(payload.headingValid, true);
    assert.equal(payload.headingTimestamp, originalTimestamp + 100);
    assert.equal(payload.timestamp, originalTimestamp);
    assert.equal(f.tracker.publishTimer, null);
});

test("rapid turns send at most every 100 ms and retain the final heading", async () => {
    const f = fixture();
    await f.tracker.start();
    f.sockets[0].open();
    f.position();
    const originalTimestamp = f.sockets[0].sent[0].timestamp;
    f.advance(20);
    f.event("deviceorientation", { webkitCompassHeading: 10 });
    const timer = f.tracker.publishTimer;
    assert.equal(f.timeouts.get(timer).delay, 80);
    f.advance(20);
    f.event("deviceorientation", { webkitCompassHeading: 50 });
    f.advance(50);
    f.event("deviceorientation", { webkitCompassHeading: 90 });
    f.tick(); // A heartbeat inside the same interval must not bypass throttling.
    assert.equal(f.tracker.publishTimer, timer);
    assert.equal(f.sockets[0].sent.length, 1);
    f.advance(10);
    f.runTimeout(timer);
    assert.equal(f.sockets[0].sent.length, 2);
    assert.equal(f.sockets[0].sent.at(-1).heading, 90);
    assert.equal(f.sockets[0].sent.at(-1).headingTimestamp, originalTimestamp + 90);
    assert.equal(f.sockets[0].sent.at(-1).timestamp, originalTimestamp);
    assert.equal(f.tracker.publishTimer, null);
});

test("compass readings before GPS neither send invented coordinates nor queue a send", async () => {
    const f = fixture();
    await f.tracker.start();
    f.sockets[0].open();
    f.event("deviceorientation", { webkitCompassHeading: 0 });
    f.advance(20);
    f.event("deviceorientation", { webkitCompassHeading: 45 });
    f.tick();
    assert.equal(f.sockets[0].sent.length, 0);
    assert.equal(f.tracker.publishTimer, null);
    assert.equal(f.timeouts.size, 0);
    f.position();
    assert.equal(f.sockets[0].sent.length, 1);
    assert.equal(f.sockets[0].sent[0].heading, 45);
    assert.equal(f.sockets[0].sent[0].headingValid, true);
});

test("room reset and Stop cancel pending turns and ignore their late callbacks", async () => {
    const f = fixture();
    await f.tracker.start();
    f.sockets[0].open();
    f.position();
    f.advance(20);
    f.event("deviceorientation", { webkitCompassHeading: 30 });
    const oldTimer = f.tracker.publishTimer;
    const lateOldSend = f.timeouts.get(oldTimer).fn;
    f.tracker.resetRoom();
    assert.equal(f.timeouts.has(oldTimer), false);
    assert.equal(f.tracker.publishTimer, null);
    f.sockets[1].open();
    f.advance(20);
    f.event("deviceorientation", { webkitCompassHeading: 60 });
    const currentTimer = f.tracker.publishTimer;
    const lateCurrentSend = f.timeouts.get(currentTimer).fn;
    lateOldSend();
    assert.equal(f.tracker.publishTimer, currentTimer);
    assert.equal(f.sockets[0].sent.length, 1);
    assert.equal(f.sockets[1].sent.length, 1);
    f.tracker.stop();
    assert.equal(f.timeouts.size, 0);
    assert.equal(f.intervals.size, 0);
    assert.equal(f.tracker.publishTimer, null);
    lateCurrentSend();
    assert.equal(f.sockets[1].sent.length, 1);
});

test("a network disconnect clears the pending compass send before retrying", async () => {
    const f = fixture();
    await f.tracker.start();
    f.sockets[0].open();
    f.position();
    f.advance(20);
    f.event("deviceorientation", { webkitCompassHeading: 45 });
    const timer = f.tracker.publishTimer;
    f.sockets[0].close();
    assert.equal(f.tracker.publishTimer, null);
    assert.equal(f.timeouts.has(timer), false);
    assert.equal(f.timeouts.size, 1); // Only the reconnect backoff remains.
    assert.equal(f.sockets[0].sent.length, 1);
});

test("stationary location refresh waits eight seconds and permits only one bounded uncached request", async () => {
    const f = fixture();
    f.enableLocationRefresh();
    await f.tracker.start();
    f.sockets[0].open();
    f.position();
    const originalTimestamp = f.tracker.fix.timestamp;
    f.advance(7999);
    f.tick();
    assert.equal(f.refreshes.length, 0);
    f.advance(1);
    f.tick();
    assert.equal(f.refreshes.length, 1);
    assert.deepEqual(f.refreshes[0].options, { enableHighAccuracy: true, maximumAge: 0, timeout: 6000 });
    f.advance(1000);
    f.tick();
    assert.equal(f.refreshes.length, 1);
    assert.equal(f.tracker.fix.timestamp, originalTimestamp);
    f.refreshes[0].success({ coords: { latitude: 40, longitude: -88, accuracy: 4 }, timestamp: f.env.Date.now() });
    assert.equal(f.tracker.fix.timestamp, originalTimestamp + 9000);
    assert.equal(f.tracker.locationRefreshRequest, null);
    f.advance(1000);
    f.tick();
    assert.equal(f.refreshes.length, 1);
});

test("stationary fallback never fabricates timestamps when the browser returns an old fix", async () => {
    const f = fixture();
    f.enableLocationRefresh();
    await f.tracker.start();
    f.sockets[0].open();
    f.position();
    const originalTimestamp = f.tracker.fix.timestamp;
    f.advance(8000);
    f.tick();
    f.refreshes[0].success({ coords: { latitude: 40, longitude: -88, accuracy: 4 }, timestamp: originalTimestamp });
    assert.equal(f.tracker.fix.timestamp, originalTimestamp);
    f.advance(4999);
    f.tick();
    assert.equal(f.refreshes.length, 1);
    f.advance(1);
    f.tick();
    assert.equal(f.refreshes.length, 2);
    f.refreshes[1].error({ code: 3 });
    f.advance(3000);
    f.tick();
    assert.equal(f.tracker.fix.timestamp, originalTimestamp);
    assert.equal(f.sockets[0].sent.at(-1).timestamp, originalTimestamp);
});

test("stationary refresh tolerates a missing API and does not run while the page is hidden", async () => {
    const f = fixture();
    await f.tracker.start();
    f.sockets[0].open();
    f.position();
    f.advance(8000);
    assert.doesNotThrow(() => f.tick());
    assert.equal(f.tracker.locationRefreshRequest, null);
    f.enableLocationRefresh();
    f.env.document.visibilityState = "hidden";
    f.tick();
    assert.equal(f.refreshes.length, 0);
    f.env.document.visibilityState = "visible";
    f.tick();
    assert.equal(f.refreshes.length, 1);
});

test("stationary refresh ignores old sharing sessions and old rooms without overlapping requests", async () => {
    const f = fixture();
    f.enableLocationRefresh();
    await f.tracker.start();
    f.sockets[0].open();
    f.position();
    f.advance(8000);
    f.tick();
    f.tracker.stop();
    await f.tracker.start();
    f.sockets[1].open();
    f.position();
    f.advance(8000);
    f.tick();
    assert.equal(f.refreshes.length, 1); // The browser cannot cancel getCurrentPosition.
    f.refreshes[0].success({ coords: { latitude: 5, longitude: 5, accuracy: 4 }, timestamp: f.env.Date.now() });
    assert.equal(f.tracker.fix.lat, 40);
    f.tick();
    assert.equal(f.refreshes.length, 2);
    f.tracker.resetRoom();
    f.sockets[2].open();
    f.tick();
    assert.equal(f.refreshes.length, 2);
    f.refreshes[1].success({ coords: { latitude: 6, longitude: 6, accuracy: 4 }, timestamp: f.env.Date.now() });
    assert.equal(f.tracker.fix.lat, 40);
    f.tick();
    assert.equal(f.refreshes.length, 3);
    f.tracker.stop();
    f.refreshes[2].success({ coords: { latitude: 7, longitude: 7, accuracy: 4 }, timestamp: f.env.Date.now() });
    assert.equal(f.tracker.fix, null);
    assert.equal(f.tracker.locationRefreshRequest, null);
    assert.equal(f.timeouts.size, 0);
});

test("stationary refresh backs off after timeout and never retries permission denial", async () => {
    const f = fixture();
    f.enableLocationRefresh();
    await f.tracker.start();
    f.sockets[0].open();
    f.position();
    f.advance(8000);
    f.tick();
    f.refreshes[0].error({ code: 3 });
    f.advance(4999);
    f.tick();
    assert.equal(f.refreshes.length, 1);
    f.advance(1);
    f.tick();
    assert.equal(f.refreshes.length, 2);
    f.refreshes[1].error({ code: 1 });
    assert.equal(f.tracker.locationPermissionDenied, true);
    assert.equal(f.tracker.fix, null);
    f.advance(30000);
    f.tick();
    assert.equal(f.refreshes.length, 2);
    assert.match(f.states.at(-1).location, /permission denied/);
});

test("a pending stationary fix cannot restore location after the watch reports permission denial", async () => {
    const f = fixture();
    f.enableLocationRefresh();
    await f.tracker.start();
    f.sockets[0].open();
    f.position();
    f.advance(8000);
    f.tick();
    f.error(1);
    f.refreshes[0].success({ coords: { latitude: 40, longitude: -88, accuracy: 4 }, timestamp: f.env.Date.now() });
    assert.equal(f.tracker.fix, null);
    assert.equal(f.tracker.locationPermissionDenied, true);
    assert.equal(f.tracker.locationRefreshRequest, null);
});

test("no invented coordinates before GPS and stale GPS/heading are visible", async () => {
    const f = fixture();
    await f.tracker.start();
    f.sockets[0].open();
    f.tick();
    assert.equal(f.sockets[0].sent.length, 0);
    f.position();
    f.event("deviceorientationabsolute", { alpha: 90, type: "deviceorientationabsolute" });
    f.advance(16000);
    f.tick();
    assert.equal(f.sockets[0].sent.at(-1).headingValid, false);
    assert.match(f.states.at(-1).location, /stale/);
    assert.match(f.states.at(-1).heading, /stale/);
});

test("reset room disconnects old socket and late old callbacks cannot replace its state", async () => {
    const f = fixture();
    await f.tracker.start();
    const old = f.sockets[0];
    const lateOpen = old.onopen;
    const oldRoom = f.tracker.room;
    f.tracker.resetRoom();
    assert.notEqual(f.tracker.room, oldRoom);
    assert.equal(old.readyState, 3);
    assert.match(f.sockets[1].url, new RegExp(`/${f.tracker.room}\\?`));
    lateOpen();
    assert.match(f.states.at(-1).connection, /Connecting/);
});

test("foreground and network reconnect do not depend on Wake Lock support", async () => {
    const f = fixture();
    await f.tracker.start();
    f.sockets[0].open();
    f.sockets[0].close();
    f.event("visibilitychange");
    assert.equal(f.sockets.length, 2);
    f.sockets[1].open();
    f.env.navigator.onLine = false;
    f.event("offline");
    assert.match(f.states.at(-1).connection, /Offline/);
    f.env.navigator.onLine = true;
    f.event("online");
    assert.equal(f.sockets.length, 3);
});

test("denied compass still permits GPS, denied GPS stops sending coordinates", async () => {
    const f = fixture();
    f.env.DeviceOrientationEvent.requestPermission = async () => "denied";
    await f.tracker.start();
    f.sockets[0].open();
    f.position();
    assert.equal(f.sockets[0].sent.at(-1).headingValid, false);
    assert.match(f.states.at(-1).heading, /permission denied/);
    f.error(1);
    const sent = f.sockets[0].sent.length;
    f.tick();
    assert.equal(f.sockets[0].sent.length, sent);
    assert.match(f.states.at(-1).location, /permission denied/);
});

test("stop clears sharing and late sensor callbacks cannot resume it", async () => {
    const f = fixture();
    await f.tracker.start();
    f.sockets[0].open();
    f.position();
    f.tracker.stop();
    f.position();
    f.event("online");
    f.tick();
    assert.equal(f.tracker.fix, null);
    assert.equal(f.sockets.length, 1);
    assert.equal(f.intervals.size, 0);
    assert.equal(f.timeouts.size, 0);
    assert.equal(f.states.at(-1).active, false);
});

test("invalid coordinates are discarded and connection timeout retries with backoff", async () => {
    const f = fixture();
    await f.tracker.start();
    f.position({ coords: { latitude: 999, longitude: 0, accuracy: 5 } });
    assert.equal(f.tracker.fix, null);
    const timeout = [...f.timeouts.values()].find((entry) => entry.delay === 12000);
    timeout.fn();
    assert.equal(f.sockets[0].readyState, 3);
    assert.ok([...f.timeouts.values()].some((entry) => entry.delay === 1000));
});

test("a sensor callback from before Stop cannot seed a restarted sharing session", async () => {
    const f = fixture();
    await f.tracker.start();
    const oldPosition = f.capturePositionCallback();
    f.tracker.stop();
    await f.tracker.start();
    oldPosition({ coords: { latitude: 40, longitude: -88, accuracy: 5 }, timestamp: 1800000000000 });
    assert.equal(f.tracker.fix, null);
    f.position();
    assert.equal(f.tracker.fix.lat, 40);
});

test("saved rooms survive reload without starting sensors or restoring any location", async () => {
    const f = fixture();
    await f.tracker.start();
    f.position();
    f.tracker.joinRoom("0123");
    f.tracker.stop();
    const reloaded = new PhoneTracker(f.env, f.tracker.config);
    assert.equal(reloaded.room, "0123");
    assert.equal(reloaded.active, false);
    assert.equal(reloaded.fix, null);
    assert.equal(reloaded.heading, null);
    assert.equal(f.watches.length, 1);
    assert.deepEqual([...f.storage.values()], ["0123"]);
    assert.match(reloaded.pairingLink(), /\?room=0123$/);
});

test("one valid room link overrides storage; duplicate or malformed room parameters do not", () => {
    for (const [query, expected] of [
        ["?room=1234", "1234"], ["?room=0000", "0000"],
        ["?room=1234&room=5678", "4321"], ["?room=12a4", "4321"],
        ["?room=12345", "4321"], ["?room=123", "4321"],
        ["?room=%EF%BC%91%EF%BC%92%EF%BC%93%EF%BC%94", "4321"], ["?room=12%2034", "4321"]
    ]) {
        const f = fixture((env, storage) => {
            env.location.href += query;
            storage.set("atlas.phoneTracker.room.v1", "4321");
        });
        assert.equal(f.tracker.room, expected, query);
        assert.equal(f.sockets.length, 0);
        assert.equal(f.watches.length, 0);
        assert.equal(new URL(f.env.location.href).searchParams.getAll("room").length, 1);
    }
});

test("corrupted or unavailable storage cannot prevent pairing or sharing", async () => {
    const corrupt = fixture((_env, storage) => storage.set("atlas.phoneTracker.room.v1", '{"room":"1234"}'));
    assert.match(corrupt.tracker.room, /^[0-9]{4}$/);
    const f = fixture((env) => {
        env.localStorage = { getItem: () => { throw Error("denied"); }, setItem: () => { throw Error("denied"); } };
        env.history.replaceState = () => { throw Error("denied"); };
    });
    assert.equal(f.tracker.roomStored, false);
    assert.equal(f.tracker.joinRoom("5678"), true);
    assert.match(f.tracker.pairingLink(), /room=5678$/);
    await f.tracker.start();
    assert.equal(f.sockets.length, 1);
});

test("joining an invalid room cannot interrupt the current session; changing room ignores old socket events", async () => {
    const f = fixture();
    await f.tracker.start();
    const old = f.sockets[0];
    const lateOpen = old.onopen;
    const room = f.tracker.room;
    for (const invalid of [null, 1234, "12345", "１２３４", " 1234", "1234/"]) {
        assert.equal(f.tracker.joinRoom(invalid), false);
        assert.equal(f.tracker.room, room);
        assert.equal(old.readyState, 0);
    }
    assert.equal(f.tracker.joinRoom("1234"), true);
    assert.equal(old.readyState, 3);
    assert.equal(f.storage.get("atlas.phoneTracker.room.v1"), "1234");
    lateOpen();
    assert.match(f.states.at(-1).connection, /Connecting/);
    assert.equal(f.sockets.length, 2);
});

test("hidden pages suspend sharing; return reconnects the same room and waits for new sensor data", async () => {
    const f = fixture();
    await f.tracker.start();
    f.sockets[0].open();
    f.position();
    f.event("deviceorientation", { webkitCompassHeading: 90 });
    const room = f.tracker.room;
    const staleCallback = f.capturePositionCallback();
    f.env.document.visibilityState = "hidden";
    f.event("visibilitychange");
    assert.equal(f.tracker.active, true);
    assert.equal(f.tracker.suspended, true);
    assert.equal(f.sockets[0].readyState, 3);
    assert.equal(f.tracker.fix, null);
    assert.equal(f.tracker.heading, null);
    assert.deepEqual(f.clearedWatches, [1]);
    f.event("online");
    f.advance(20000);
    f.tick();
    assert.equal(f.sockets.length, 1);
    f.env.document.visibilityState = "visible";
    f.event("visibilitychange");
    assert.equal(f.tracker.room, room);
    assert.equal(f.watches.length, 2);
    f.sockets[1].open();
    staleCallback({ coords: { latitude: 1, longitude: 1, accuracy: 2 }, timestamp: f.env.Date.now() });
    f.tick();
    assert.equal(f.sockets[1].sent.length, 0);
    f.position();
    assert.equal(f.sockets[1].sent[0].lat, 40);
    assert.equal(f.sockets[1].sent[0].headingValid, false);
});

test("page restoration resumes an active session but never restarts after Stop", async () => {
    const f = fixture();
    await f.tracker.start();
    f.tracker.suspend();
    f.tracker.resume();
    assert.equal(f.sockets.length, 2);
    assert.equal(f.watches.length, 2);
    f.tracker.stop();
    f.tracker.resume();
    f.event("visibilitychange");
    assert.equal(f.sockets.length, 2);
    assert.equal(f.watches.length, 2);
    assert.equal(f.tracker.active, false);
});

function wakeLockFixture(f) {
    const locks = [];
    f.env.navigator.wakeLock = { request: async () => {
        const lock = {
            releaseListener: null, released: false,
            addEventListener: (_name, listener) => { lock.releaseListener = listener; },
            release: async () => { lock.released = true; if (lock.releaseListener) lock.releaseListener(); }
        };
        locks.push(lock);
        return lock;
    } };
    return locks;
}

test("wake lock release is visible and can be retried; hiding releases and foreground reacquires", async () => {
    const f = fixture();
    const locks = wakeLockFixture(f);
    await f.tracker.start();
    assert.equal(f.tracker.wakeLock, locks[0]);
    assert.equal(f.states.at(-1).needsWake, false);
    await locks[0].release();
    assert.equal(f.states.at(-1).needsWake, true);
    assert.match(f.states.at(-1).wake, /released/);
    await f.tracker.requestWakeLock();
    assert.equal(locks.length, 2);
    f.env.document.visibilityState = "hidden";
    f.event("visibilitychange");
    assert.equal(locks[1].released, true);
    f.env.document.visibilityState = "visible";
    f.event("visibilitychange");
    await Promise.resolve();
    assert.equal(locks.length, 3);
    assert.equal(f.tracker.wakeLock, locks[2]);
    f.tracker.stop();
    assert.equal(locks[2].released, true);
});

test("wake lock rejection remains actionable and does not break GPS sharing", async () => {
    const f = fixture();
    f.env.navigator.wakeLock = { request: async () => { throw Error("low battery"); } };
    await f.tracker.start();
    assert.match(f.states.at(-1).wake, /unavailable/);
    assert.equal(f.states.at(-1).needsWake, true);
    f.sockets[0].open();
    f.position();
    assert.equal(f.sockets[0].sent.length, 1);
});

test("a wake lock request completing after Stop releases its lock", async () => {
    const f = fixture();
    let fulfill;
    let released = false;
    f.env.navigator.wakeLock = { request: () => new Promise((resolve) => { fulfill = resolve; }) };
    await f.tracker.start();
    f.tracker.stop();
    fulfill({ release: async () => { released = true; } });
    await Promise.resolve();
    await Promise.resolve();
    assert.equal(released, true);
    assert.equal(f.tracker.wakeLock, null);
    assert.equal(f.states.at(-1).active, false);
});

test("a pending wake lock from before hiding is released before the new foreground lock is acquired", async () => {
    const f = fixture();
    const pending = [];
    const oldLock = { released: false, release: async () => { oldLock.released = true; } };
    f.env.navigator.wakeLock = { request: () => new Promise((resolve) => { pending.push(resolve); }) };
    await f.tracker.start();
    f.env.document.visibilityState = "hidden";
    f.event("visibilitychange");
    f.env.document.visibilityState = "visible";
    f.event("visibilitychange");
    assert.equal(pending.length, 1);
    pending[0](oldLock);
    await Promise.resolve();
    await Promise.resolve();
    assert.equal(oldLock.released, true);
    assert.equal(pending.length, 2);
    const newLock = { release: async () => {}, addEventListener: () => {} };
    pending[1](newLock);
    await Promise.resolve();
    assert.equal(f.tracker.wakeLock, newLock);
});
