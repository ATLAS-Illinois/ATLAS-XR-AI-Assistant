# Phone tracker companion

Prepared local replacement for the source served at `https://djmikelee.github.io/quad-tracker/`.
Creating these files does **not** change that deployed site. The Unity app continues to direct users to the deployed URL until its owner publishes this replacement there.

## Deployment

1. Review `index.html`, `tracker.js`, and `app.js` in the website's repository or hosting workflow.
2. Create deployment-only `config.js` from `config.example.js`. Set `relayHost` to the same PieSocket host/path configured in Unity, without the `wss://` prefix. Set `publicApiKey` to the matching browser-publishable client key. No credential values are included here.
3. Keep `config.js` out of source control; this directory's `.gitignore` excludes it. A hosting workflow may generate it at deployment. Anything served to a browser is public: **never insert a privileged API secret**, even through an environment variable at build time.
4. Publish `index.html`, `tracker.js`, `app.js`, and the deployment-generated `config.js` together over HTTPS. Retain the current public URL to avoid changing Unity's instructions. Publishing requires authorization for the external website.
5. Reload the page on the phone, start sharing, grant location/compass permissions, and enter the four-digit room in the headset. The page remembers its room; changing rooms disconnects the previous room immediately. A reload never starts location sharing automatically.

No packages or new services are required. QR rendering retains the existing qrcodejs dependency and URL. If it is unavailable, pairing by the visible number still works. GPS/compass data is sent only after Start; Stop closes the socket and removes sensor subscriptions. Background location is not guaranteed by mobile browsers: keep the page visible and the phone unlocked.

## Faster setup and screen behavior

- Open `https://djmikelee.github.io/quad-tracker/?room=1234` to preselect a room. Exactly one `room` parameter containing four ASCII digits is accepted, including leading zeroes. Invalid or repeated parameters fall back to a valid saved room or a newly generated room. Location sharing still requires **Start sharing location**.
- The last room is saved in browser storage, with no coordinates, heading, or sharing permission saved. **Pairing and next time** lets the user join an existing room or copy its link. Bookmark that link or add it to the phone's home screen to avoid looking up the site each time. Storage rejection/private browsing has a room-link fallback. This is a browser shortcut, not a native background location app.
- Both devices need access to the existing internet relay; they do not need the same Wi-Fi network. A phone hotspot is needed only when it is the headset's source of internet. The companion cannot enable a hotspot or change headset Wi-Fi settings.
- **Screen** shows whether the browser granted screen wake lock. The page requests it after Start and after returning to the foreground. If the OS releases it while visible, **Keep screen awake** offers an explicit retry. Rejection or lack of browser support does not stop networking or GPS.
- On hiding/locking the phone, the page closes its relay socket, stops the GPS watch, and discards live sensor readings. Returning to the visible page reconnects to the same room and starts a new watch. Old callbacks cannot restore the pre-lock fix, and no location is sent until a new callback arrives. Restoring a previously active page from the browser's back/forward cache can resume it; pressing **Stop sharing** prevents that resume. A full reload always requires Start again.
- Wake lock can reduce accidental automatic screen sleep, but it cannot override manual locking, battery policies, app switching, or browser suspension. GPS while the phone is locked remains unsupported. A true locked-screen experience needs a separately scoped native phone companion with background-location permissions.

Primary platform references: [W3C Geolocation](https://www.w3.org/TR/geolocation/) describes waiting while the document is hidden; [MDN Screen Wake Lock API](https://developer.mozilla.org/en-US/docs/Web/API/Screen_Wake_Lock_API) describes visible-document requirements, OS release, and reacquisition after returning. These restrictions are not solved by a browser shortcut.

## Protocol

WebSocket URL shape remains `wss://{relayHost}/{room}?api_key={publicApiKey}&notify_self=0`.
The relay receives a plain JSON object with these fields:

| Field | Meaning |
| --- | --- |
| `lat`, `lon` | Finite latitude and longitude in degrees. No payload is sent before the first valid location. |
| `timestamp` | Original geolocation fix time, Unix milliseconds. Heartbeats **do not** advance this time. |
| `accuracy` | Browser-reported location accuracy, metres. |
| `heading` | Clockwise phone compass heading in degrees; use only when `headingValid` is true. |
| `headingTimestamp` | Last accepted compass sample time, Unix milliseconds. |
| `headingValid` | False when unavailable or older than five seconds. |

Compass changes send the most recent values independently of GPS callbacks, with at least 100 milliseconds between messages (up to ten updates per second). Turns within that interval are combined into one pending update using the newest heading. A one-second heartbeat remains as a fallback. Location older than 15 seconds is marked stale in the page and retains its original timestamp for Unity's freshness checks. Safari's `deviceorientation`/`webkitCompassHeading` and absolute orientation events are supported, including exactly 0 degrees. Relative-only alpha is not advertised as an absolute compass.

Some browsers reduce GPS watch callbacks when the phone stays in one place. While sharing on a visible page, the heartbeat requests a new uncached fix once the existing fix is eight seconds old. Only one request runs at a time, with a six-second timeout and five-second retry cooldown. Permission denial stops those requests until sharing is restarted. The original sensor timestamp is always retained, and results from an earlier room or sharing session are ignored. This supplements the GPS watch without claiming an old location is fresh.

Connection retries use increasing delays (one to 30 seconds). Foreground and network recovery work even when Screen Wake Lock is unavailable or rejected. Late callbacks from an old room/socket are ignored. Connected to the relay does not establish that a headset has joined the room.

## Checks

From this directory, run:

```powershell
node --check tracker.js
node --check app.js
node --test tracker.test.cjs
```

These checks simulate network and sensor events without requesting phone location or connecting to PieSocket. They cover immediate compass updates, throttled turns and their final heading, heading-only heartbeats, stationary fix refresh, original fix timestamps, north at zero degrees, invalid coordinates, stale samples, room reset, old callbacks and pending-send cleanup, network/foreground reconnect without Wake Lock, denied permissions, timeout retry, and Stop. Additional cases cover saved-room reload, leading-zero links, malformed/duplicate links, corrupt/blocked storage, joining rooms, hidden-page recovery with fresh sensors, page restoration, wake-lock release/rejection, and late wake-lock completion after Stop.

Physical acceptance check after deployment:

- Start on iOS Safari and/or Android Chrome; confirm permission feedback and matching room number.
- Rotate the phone while stationary. Verify the headset receives new headings without a new GPS fix.
- Interrupt networking, restore it, and return to the page. Confirm it reconnects and reports stale data until sensors recover.
- Tap New room number and verify the headset's Change room flow can pair to it; old room callbacks must have no effect.
- Stop sharing and verify the headset shows a lost/unavailable phone signal rather than a live arrow.
- Deny compass permission while allowing location. Verify location works and direction stays unavailable.
- Reload or reopen the room link. Verify the same room remains selected and no GPS sharing begins until Start is tapped.
- Hide/lock the phone and return. Verify the same room reconnects, fresh GPS is required, and the screen-awake status is accurate. Test low-power mode and manual wake-lock retry separately.

The phone's compass follows the phone, not headset yaw. Hold the phone flat in portrait orientation for this stage. Browser compass accuracy, magnetic interference, true versus magnetic north, background restrictions, and physical headset behavior still require device testing. This companion supplies no map tiles, routing, or location authentication; four-digit rooms preserve the existing prototype pairing model.
