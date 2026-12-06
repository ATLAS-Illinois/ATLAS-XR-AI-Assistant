# Camera, phone connection, and navigation

Publication note (2026-12-06): dated validation results below are historical records from the local project. `Reports/` paths refer to a private local archive that is not included in this repository. They are not fresh test results for this checkout. See the [project README](../../README.md) for the published setup.

Last updated: 2026-10-18 (assisted destination wording, provider identity checks and alternative-match confirmation; new device validation remains separate)

## Role in the project

These systems implement three parts of the user's stated Ray-Ban Meta Display replication attempt on Quest: viewing/capturing the forward-facing camera feed, synchronizing location from a phone, and displaying location/navigation information. Camera/sample descriptions retain the original inspection scope. Stage one repaired destination-compass recovery; stage two adds a pedestrian route preview and navigation panel. Source behavior, Editor validation, external website deployment, and physical phone/headset tests are separate evidence.

The only configured build scene is `Assets/Scenes/UI Quest Display.unity`. The Camera Page, Gallery Page, and Map Page are panels within that scene, not separate Unity scenes. They are inactive in the inspected editor state and activated through the display UI. The root camera-access object remains active. See [main scene](../scenes/ui-quest-display.md) and [script reference](../scripts/camera-phone-and-samples.md).

## October 18 destination search update

Direct Photon search still runs first. If its validated nearby-place selection fails, `MapSearch` makes one separate Gemini request using the existing API configuration and the Assistant's first configured model. `DestinationQueryPlan` requests up to three unverified canonical-name/address/city hints. It has no camera, conversation history, TTS, Google Search tool, or output coordinate fields. Campus context is supplied within 15 km of UIUC; elsewhere only a coarse 0.1-degree area is sent. This is name normalization and map search, not a claim of web-grounded address verification.

For each hint, the app searches by name/address/city and, if needed, canonical name alone. Final positions must be actual Photon GeoJSON points with OSM identities, within 50 km, with exact canonical name and compatible city. City/street centroids and transit stops cannot substitute for a requested landmark. Conflicting mapped street numbers/streets are rejected. ECEB has a verified data discrepancy: Illinois lists 306 North Wright Street, Urbana, while Photon labels its correct building record `R8840902` as 306 South Wright Street, Champaign. The street-direction exception is limited to that OSM identity; Urbana/Champaign equivalence is limited to the campus area. The UI displays the map provider's address, without claiming it is the official postal address or entrance.

The original transcript remains visible in the noninteractive readout. A suggested result shows **Did you mean** and must be accepted with **Use destination**. Multiple verified interpretations expose **Next match** through the existing change-destination control; **Speak** starts a new query. In particular, Armor can mean Alma Mater or the nearby Armory, so it is not silently rewritten to one destination. Explicit spoken location clauses and trailing city after a canonical name/acronym are checked against the chosen record; this is bounded text validation, not a guarantee of understanding every possible spoken phrasing.

Search cancellation, GPS freshness/accuracy, and movement guards apply across AI and geocoder stages. There is one AI request and at most six assisted geocoder requests per submitted search, serialized with the existing two-second request-start interval. Direct successful searches never call Gemini. HTTP errors and usage limits remain actionable failures; the app does not invent coordinates or start navigation after an unresolved lookup. Gemini output is not cached; map responses retain the existing ten-minute bounded cache. Existing Gemini billing applies to the optional fallback request.

See `Reports/2026-10-18-MapDestinationSearch/` for provider evidence, automated regression results, live public-coordinate service probes, and Editor UI validation. These are separate from rebuilding Android and physical phone/Quest walking tests.

## October 12 implementation update

This update addresses the reported wrong Illini Union destination and repeated phone setup/recovery work. `MapSearch` now obtains coordinates from Photon/OpenStreetMap place records instead of Gemini-generated coordinates. It requires a unique matching nearby place, shows its name and address, and retains explicit **Use destination** confirmation. `DestinationSearchData` validates GeoJSON point geometry, finite coordinates and OSM identity; ambiguous, unrelated or more-than-50-km-away results prompt a more specific search. Provider data can still be incomplete or inaccurate, so a recognized name is not proof of the correct entrance or a safely walkable route.

Fresh location is still limited to 15 seconds. New `PhoneTether.HasUsableLocation` additionally rejects known accuracy above 50 metres (or invalid accuracy). Unknown accuracy from the legacy companion remains accepted for compatibility, with no claim that its precision or original sensor age is known. Searching, accepting a place, requesting/recalculating a route and starting navigation use this guard. Existing route progress already rejects known poor accuracy; navigation now visibly pauses guidance when location is stale or inaccurate. A route preview whose starting point is over 50 metres from the current location is recalculated for review before Start.

The headset remembers only the last room that received a fresh fix, restores it on a later launch, and retains manual Retry/Change room recovery. **Change room** clears the saved pairing. App suspension cancels its socket session and clears samples; resume reconnects and waits for fresh data. Stale guidance tells the user to unlock the phone and reopen the tracker. No location history or credentials are stored by the new room preference.

The prepared `Tools/PhoneTracker/` changes add persistent rooms, strict `?room=1234` links, existing-room entry, a copyable shortcut link, screen-awake status/retry, and foreground recovery. A full reload still requires **Start sharing location**. Hiding the page stops its watch/socket and discards live samples; returning starts a new sensor watch and reconnects to the same room. These changes remain **local and unpublished**. A browser shortcut and Screen Wake Lock do not provide locked-screen/background GPS; a native companion would require separate work. Both devices still need internet, but do not need the same Wi-Fi network when using the internet relay.

Current integration validation is recorded in `Reports/2026-10-12-fixes/VALIDATION.md`: successful Unity compilation, 379/379 Unity assertions, one public-coordinate Photon HTTPS success, and an isolated text-fit check using the current instruction font/bounds. Final Editor Console had zero errors and three device/account environment warnings; Play Mode was stopped and the saved scene remained unchanged. Earlier validation below remains historical. Phone-only validation in `Reports/2026-10-12-fixes/phone-tracker-validation.md` covers 30 simulated tests plus syntax checks and a background mobile-size UI review, without sensor permissions or relay access. No new Android build or physical phone/Quest pass occurred. Deployment and real outdoor/pause/resume testing remain necessary.

## Camera capture

On September 27 the approved Meta SDK upgrade from 85 to 207 resolved the public Editor/Link camera implementation limitation. On physical Quest 3 over Link, the main-scene `PassthroughCameraAccess` reported playing with a 1280x960 texture and 1408 fresh-frame samples during a 20-second observation. The user's Assistant request then produced a workstation description. This validates raw Link camera access, not Unity Game View/compositor screenshot inclusion or a new Android build. See [validation record](../validation/sdk207-link-camera.md).

- Source: `Assets/Scripts/PassthroughCameraPictureTaker.cs`, class `PassthroughCameraSamples.PassthroughCameraPictureTaker`.
- Input is the modern `Meta.XR.PassthroughCameraAccess` component, not the legacy sample `WebCamTextureManager`.
- Required references: camera access component, masked live `RawImage`, mask rectangle, zoom `Slider`, preview `RawImage`, flash overlay `Image`; optional `debugImage` fallback.
- Enabling the page waits up to three seconds for `IsPlaying`, then binds the live texture or fallback image.
- Zoom scales the live image inside its mask. `TakePicture()` crops the displayed central area using its scale and UV rectangle, creates a `Texture2D`, appends it to `CapturedPictures`, and briefly shows flash and preview feedback.
- Capture copies a camera texture to a temporary render target and reads the cropped area back to the CPU. It is a real texture capture path, with no timing or performance validation in this scan.
- `CapturedPictures` exposes an in-memory read-only list consumed by the gallery. `DisposeAllCaptured()` explicitly releases stored textures. The capture component does not save files, restore a gallery after restarting, export images to a phone, share images, or record video.
- If the camera is unavailable, capture can append the debug image. A visible gallery picture by itself is therefore not proof that the headset camera worked.
- The camera page's scene configuration uses `FollowAtDistance` at 0.37 metres from `CenterEyeAnchor`; detailed panel behavior belongs to the UI documentation.

## Camera permissions and imported sample distinction

`Assets/PassthroughCameraApiSamples/PassthroughCamera/Scripts/PassthroughCameraPermissions.cs` is reused in the main scene. It exposes explicit permission-request behavior for Android camera, headset camera, and configured startup permissions. Merely attaching this sample component does not call `AskCameraPermissions()` by itself: its original caller is the legacy `WebCamTextureManager.Awake()`. Modern `PassthroughCameraAccess` has its own SDK lifecycle; actual prompt ownership should be verified before adding another permission requester.

The imported legacy camera samples also contain camera enumeration, intrinsics, camera-to-world projection, brightness estimation, shader effects, and local YOLO inference. Those are a separate set of demonstrations. The presence of their assets does not make them part of the assistant's capture/gallery workflow. None of their scenes is in current build settings. Their editor manifest preprocessor still runs at build time and can require the headset-camera permission in `Assets/Plugins/Android/AndroidManifest.xml`.

Metadata identity caution: imported WebCamTextureManager.cs and MRUK PassthroughCameraAccess.cs share the same .meta GUID. The current main scene was checked live and resolves to PassthroughCameraAccess. Static GUID matching alone is ambiguous; verify resolved components before modifying legacy sample references. This scan did not change the metadata or test affected example scenes.

## Phone connection

- Source: `Assets/Scripts/PhoneTether.cs`; `PhoneData` has latitude/longitude/heading plus optional GPS timestamp, heading timestamp, accuracy, and heading-validity fields.
- `Awake()` loads PieSocket configuration from `Resources/API_Secrets` through `APIConfig`; credential values are deliberately excluded from these docs.
- `ConnectToRelay(roomCode)` accepts exactly four ASCII digits and opens an asynchronous TLS 1.2 WebSocket. Socket callbacks queue data/state through a lock; Unity's update loop applies them. A session generation prevents a superseded socket from changing the current room or status. Credential-bearing WebSocket diagnostics are suppressed.
- States distinguish idle, connecting, waiting for GPS, tracking, signal loss, reconnecting, and configuration error. A relay connection alone does not prove that the phone joined the room.
- `HasFreshLocation` requires an active component, an open socket, and a valid fix no older than 15 seconds. `HasFreshHeading` additionally requires an accepted compass sample no older than five seconds. Connection attempts time out after 12 seconds; waiting 15 seconds for the first location produces an actionable no-location status. Disconnect/error retries use increasing delays capped at 30 seconds.
- `HasUsableLocation` adds the known-accuracy limit of 50 metres for search, destination acceptance, route creation/recalculation, and navigation start. `NaN` accuracy remains the legacy compatibility path; it does not certify accuracy.
- Enhanced JSON messages preserve the original GPS/heading times, in Unix milliseconds. Repeated heartbeats do not refresh an old fix. Invalid/missing coordinates, control messages, malformed JSON, non-finite numbers, and invalid coordinate ranges are rejected. Heading validity is independent of GPS validity.
- Legacy `{lat, lon, heading}` messages remain supported. Without sensor timestamps, only time since receipt can be measured; the receiver cannot establish how old the phone's original sensor reading was.
- Stage two exposes `currentAccuracyMeters` and `locationRevision` for accepted location samples. Accuracy is unknown (`NaN`) for the existing legacy webpage. The revision lets navigation consume accepted fixes independently of frame rate; enhanced compass-only packets with an unchanged GPS timestamp do not become new GPS fixes.
- Disabling the Map Page cancels the socket/session and clears live samples while retaining the room number. Reopening reconnects to that room and waits for fresh GPS. A fresh fix saves the working room in `PlayerPrefs` for later launches; connecting to the relay alone does not replace it. `RetryConnection()` reconnects the retained room; `ResetConnection()` closes it, cancels retries, clears samples, and forgets the room both in memory and in preferences.
- `OnApplicationPause` cancels and clears the active session without discarding its requested pairing. Resume reconnects if the component remains active and the room is valid. Signal-loss messages direct the user to unlock the phone and reopen its tracker; stale GPS never becomes fresh merely because the socket remains connected.
- `ForceDebugConnection()` is an Inspector context-menu convenience using a four-character debug room code, not simulated GPS input.

This is network relay logic, not Bluetooth tethering, AirTag hardware communication, or simulated location. The screen still instructs users to visit `djmikelee.github.io/quad-tracker/`.

### Phone companion deployment boundary

`Tools/PhoneTracker/` now contains a maintainable replacement companion and its deployment/acceptance instructions. It preserves four-digit/QR pairing and the existing PieSocket URL/payload shape. Compass events publish independently of GPS at up to ten messages per second, retaining the newest turn when throttled; a one-second heartbeat remains. When a visible page has an eight-second-old GPS fix, a bounded uncached location request supplements the GPS watch. Original sensor timestamps, GPS accuracy and compass-validity feedback, Safari orientation support including 0 degrees, reconnect/backoff, new-room reset, and Stop sharing are preserved. Foreground/network recovery does not depend on Wake Lock availability. No new service or package is required.

As of October 12, a valid room is restored from one `room` URL parameter or local browser storage, with a new random room as fallback. Duplicate/non-digit parameters and invalid saved values cannot select a room. The page saves only the room; it never restores GPS data or automatically starts sharing after a reload. Pairing controls support a manual existing room, a copyable link and bookmark/home-screen instructions. Screen-awake state is visible with an explicit retry if the OS releases it. Hiding stops the watch and relay, clears samples and invalidates late sensor callbacks; foreground/back-forward restoration can resume a previously active session, but never one explicitly stopped.

The local companion contains no credential values; `config.example.js` has empty placeholders and deployment-only `config.js` is ignored. Anything sent to a browser is public and must never contain a privileged API secret. The existing short room numbers preserve prototype pairing; they do not authenticate access to location data.

**Preparing these files has not published changes to the external website.** Its owner must deploy them at the existing URL with the matching browser-public relay configuration before the enhanced phone behavior is available. The hosted legacy behavior described here was inspected in September and has not been rechecked during this documentation update. Keep the page visible and phone unlocked; browsers do not guarantee background GPS/compass delivery. Screen Wake Lock can prevent automatic sleep when granted but cannot override manual locking or OS restrictions. See `Tools/PhoneTracker/README.md` for protocol details, platform references and device acceptance scenarios.

## Destination search and direction display

`Assets/Scripts/MapSearch.cs` reuses `AppDictationExperience`, `PhoneTether`, `SpatialAirTag`, the microphone toggle, underlying TMP input, and page labels. Its existing serialized `AIManager` reference supplies the model name for the optional wording fallback described above; the Assistant request pipeline is not invoked. The live Ray-Ban shell presents the underlying text as a noninteractive readout. The Map page retains a state-dependent submit button plus Retry connection, Change room, and Change destination/Next match controls. The current flow is:

1. Say a room number, review it, then select **Connect**. Use **Speak** again to correct it; keyboard entry is not part of the current shell. Dictation only fills the readout; it does not immediately connect. Exactly four digits are required; digit words (including "oh" for zero) may be normalized. Invalid extra words/characters are rejected instead of silently discarded. A successful socket connection stays in the room stage until fresh GPS arrives.
2. A wrong room can be edited and submitted again. Editing a pending room cancels its connection, so a late packet cannot silently accept it. **Retry connection** uses the retained number; **Change room** closes/resets its session, clears the destination, and restores room entry. These controls remain available after lost signal.
3. Say and review a destination, then select **Find destination**. The configurable default endpoint `https://photon.komoot.io/api/` receives the cleaned query plus phone coordinates rounded to three decimal places for relevance bias. `DestinationSearchData` validates named/addressed OSM place records and chooses a unique matching result within 50 km. A building is preferred over a similarly named transit stop unless transit was requested. An unsuccessful validated direct lookup can trigger one AI wording request followed by independently checked Photon queries. Unresolved responses keep the original text visible and prompt another spoken query.
4. The provider place name and address are shown for review with Photon/OpenStreetMap attribution. Select **Use destination** to commit it. Multiple assisted interpretations expose **Next match**; **Speak** replaces the query. Both searching and accepting require fresh, usable phone location. Pending results are rejected if location becomes unusable, moves over 1 km during search, or places the result over 50 km away at confirmation. Requests are aborted/disposed and versioned so obsolete replies cannot overwrite a newer choice.
5. Dictation and input listeners are scoped to page enable/disable. Leaving the page cancels speech/search activity. Speech completion has a bounded waiting period; failure leaves the readout and a retry instruction. Remote text is displayed without rich-text interpretation.

Place requests are initiated only by explicit search, with one active app request, at least two seconds between request starts, a 20-second timeout, disabled redirects, a 256 KiB response limit, and a bounded ten-minute in-memory cache. Requests include identifying User-Agent and visible provider attribution; query strings/location are not logged. Search transmits the user's query and approximate origin to Photon; routing subsequently sends start/destination to TrailSplits. No new API key, package or scene rig is added.

`Assets/Scripts/SpatialAirTag.cs` computes geographic bearing and haversine straight-line distance. The main scene now selects **PhoneHeading**, following the user's explicit request that turning the phone rotates the arrow. Its angle is destination bearing minus current phone heading; the arrow's top means the top of a flat, portrait-oriented phone. It requires fresh location and compass data and is labelled phone-relative. MapSearch displays compass availability separately from GPS availability. This is not calibrated to headset yaw; putting the phone in a pocket or turning the headset independently does not produce headset-relative directions. NorthUp remains an alternative component mode, but is not selected on the main Map Page.

Target existence is explicit, so `(0,0)` is a valid destination rather than a no-target sentinel. Invalid targets are rejected. Losing fresh location hides the arrow and clears its dedicated distance label; restoring location snaps to the current bearing instead of animating from an obsolete direction. `MapSearch` owns separate connection/instruction labels, so a confirmed destination cannot hide connection-loss feedback and distance updates cannot overwrite instructions.

The Map page's microphone is its initial focus. The shell skips the noninteractive text readout and navigates between microphone, recovery, and submit controls. The existing display placement, rig, and microgesture input remain the foundation. See [display/input](display-and-input.md).

```mermaid
flowchart LR
  Phone[External phone webpage] --> Relay[PieSocket relay]
  Relay --> Tether[PhoneTether: position and heading]
  Speech[Meta Voice dictation] --> Review[Readout and explicit submit]
  Review --> Search[MapSearch: room or destination]
  Search --> Photon[Photon and OpenStreetMap place data]
  Search --> Hints[Optional AI name and address hints]
  Hints --> Photon
  Photon --> Confirm[Review name and address, then Use destination]
  Confirm --> Target[Validated target coordinates]
  Target --> Arrow[Phone-relative arrow and straight-line metres]
  Tether --> Arrow
```

## Stage two: pedestrian route preview and guidance

The original stage-two implementation added page-local components under `Assets/Scripts/Navigation/` without a new XR rig, package or global manager architecture. Its main-scene panel and component references passed the historical scoped Editor/Play Mode validation recorded below. October 12 adds the separate Photon place-search helper; that earlier validation does not establish acceptance of the new search/recovery changes.

### User flow and ownership

1. Four-digit pairing, editable dictation and explicit **Use destination** confirmation remain. Photon/OpenStreetMap now supplies the confirmed place coordinate. TrailSplits independently supplies the route and turn data.
2. `MapSearch` hands a confirmed destination to `WalkingNavigation.PreviewDestination()`. The controller requests a real pedestrian route and shows a north-up route overview, route distance and approximate walking duration. **Start walking** is a separate action. A provider error leaves recovery controls available instead of silently relabelling straight-line compass guidance as a route.
3. While navigating, a maneuver card presents the next provider-derived turn, distance to that step, remaining route distance and approximate time. The compact map can follow phone heading or use north-up orientation. Zoom, Recalculate, End and Back controls reuse focused uGUI navigation.
4. Back returns to the original input/recovery view; **View route** restores the selected route. Change destination, editing a destination, and Change room clear/cancel navigation. Retry connection retains the selected destination. Closing the Map Page cancels active route requests; fresh phone data is required before location-dependent guidance resumes.
5. `WalkingNavigation` disables `SpatialAirTag` while its map panel owns guidance and re-enables it on returning to input, avoiding competing arrow/text writers. The standalone compass remains explicitly straight-line and phone-relative.

### Components and data

| File | Responsibility |
| --- | --- |
| `WalkingRouteData.cs` | `GeoCoordinate`, provider route/turn records, and `WalkingRouteProgress`: projection onto path segments, remaining distance, next maneuver, uncertain/off-route/arrival states. |
| `WalkingRouteProvider.cs` | Cancelable HTTPS pedestrian route fetch and bounded OSRM response parsing. No geocoding, tile fetching, keys or package dependencies. |
| `WalkingNavigation.cs` | Preview/start/end/back/recalculate state, fresh/usable phone fixes, paused-guidance status and route panel controls. |
| `DestinationSearchData.cs` | Pure Photon request construction and bounded GeoJSON place validation, name/address matching, ambiguity and distance guards. |
| `DestinationQueryPlan.cs` | Bounded structured name/address/city hints; accepts no model coordinates and constructs follow-up map queries. |
| `RouteMapView.cs` | Compact Web Mercator view, phone-heading/north-up presentation, route overview, visible raster tiles and cache lifecycle. |
| `RouteMapGraphic.cs` | uGUI route line, destination marker and current-position/heading marker. No independent Camera or Canvas. |

`WalkingRouteProgress` consumes new accepted fixes rather than assuming a frame is a new observation. It uses accuracy when supplied, conservative defaults when absent, bounded forward matching and repeated observations for off-route/arrival decisions. It does not call a remote service per GPS update. Off-route status exposes **Recalculate**. Arrival is proximity to the routed endpoint, not proof of reaching a building entrance. Remaining time is estimated from route duration and remaining path distance, not live pedestrian traffic or measured walking speed.

### Routing service and prototype limits

The default serialized endpoint is `https://api.trailsplits.com/route/v1`. Current TrailSplits documentation identifies its own walking router, accepting the Valhalla request contract and returning OSRM-format responses with polyline6 geometry regardless of the requested format. HTTPS POST requests still explicitly select `costing: pedestrian`, `format: osrm`, `shape_format: geojson`, and English metric directions for compatibility with the older service. The parser accepts both GeoJSON LineString geometry and bounded precision-six encoded geometry; supported weight labels are `pedestrian` and `trailsplits` (absent weight remains backward compatible). Every step must still be `walking`. It checks valid coordinates, two endpoint snaps no farther than 100 metres, ordered maneuvers, finite distance/duration, maximum 10,000 geometry points and a 2 MiB response. Encoded geometry rejects truncated pairs, invalid characters, excessive varints and invalid coordinates. Maneuver wording remains deterministic from provider facts; additional instruction strings do not override those facts.

### September 27 standalone report and response-format repair

The user reported a successful standalone Build and Run on Quest 3. The supplied recording shows phone pairing, map tile loading, and an outdoor destination preview failing with "The service did not return a walking-only route." That message was reproduced in the Editor with a public Berlin route response: the service returned `weight_name: trailsplits` and all-walking steps, which the previous parser rejected. Its geometry was also an encoded polyline6 string, incompatible with the previous GeoJSON-only parser. Indoor GPS uncertainty is a separate limitation, not the demonstrated cause of this rejection.

The provider now handles both response formats and preserves nonwalking-mode, endpoint, geometry and maneuver guards. Runtime attribution names TrailSplits. Unity validation passed 81 parser checks and 48 progress checks; an actual production-provider request in Play Mode accepted 224 geometry points, 28 maneuvers, 1,949 metres and 1,571 seconds. Play Mode was stopped and the temporary provider removed. See `Tools/MapValidation/Fixtures/BerlinTrailSplitsPolyline6WalkingRoute.json` and `Tools/MapValidation/README.md`. The existing headset build predates this repair; rebuilding and repeating the physical destination test remains necessary.

At the September 27 check, the live phone webpage still omitted sensor accuracy and original timestamps, and route creation/start required fresh location without gating reported accuracy. October 12 adds the known-accuracy guard; unknown accuracy remains a legacy compatibility path pending companion deployment. Accepted route snapping up to 100 metres can still put the route beyond progress tracking's off-route threshold. The September provider repair did not publish the phone website or change XR-provider/settings.

The provider permits only one app request at a time, spaces request starts by at least two seconds, bounds each active request to 20 seconds, disables redirects and suppresses stale callbacks after cancellation or page disable. Before accepting a route, `MatchesRequestedEndpoints` independently requires the first and last geometry points to be within 100 metres of the original requested start and destination; provider-reported snap distances alone cannot establish that a response belongs to the request. Its endpoint remains configurable. The identifying User-Agent is `XR-AI-Assistant/0.2 (+https://github.com/DJMikeLee/quad-tracker)`.

TrailSplits explicitly offers its [public API](https://trailsplits.com/api) without an account or key for hobby, research and non-commercial use. It requires attribution to TrailSplits and OpenStreetMap, reasonable request payloads and no tight request loops; commercial or higher-volume use requires operator contact. The service is a developer preview with evolving endpoints and no production availability or accuracy guarantee. Start/destination coordinates reach the provider; review its [privacy policy](https://trailsplits.com/about/privacy) and [terms](https://trailsplits.com/about/terms) before distribution. Keep attribution visible and provide access to the [OpenStreetMap licence](https://www.openstreetmap.org/copyright) and [map issue reporting](https://www.openstreetmap.org/fixthemap).

The request contract is documented by [Valhalla](https://valhalla.github.io/valhalla/api/route/api-reference/) and the compatible response by the [OSRM API](https://project-osrm.org/docs/v5.24.0/api/). A public Berlin example is stored at `Tools/MapValidation/Fixtures/BerlinTrailSplitsWalkingRoute.json`; it is not a recording of the user's location. Its requested coordinates were **52.516247, 13.377485** to **52.515004, 13.351221** (latitude, longitude), with response endpoint snaps of 1.461 and 2.117 metres. Strict TLS 1.2 Windows diagnostics returned HTTP 200 and the parser retained 55 points, seven maneuvers, 1,815.325 metres and 1,293.406 seconds. Actual Unity runtime acceptance used different public endpoints, recorded separately below.

The earlier FOSSGIS OSRM candidate (`routing.openstreetmap.de/routed-foot`) failed Unity's HTTPS negotiation even though Windows HTTP succeeded. TLS 1.2-only diagnostics failed and TLS 1.3 succeeded on the FOSSGIS OSRM and Valhalla hosts. TrailSplits was chosen after strict TLS 1.2 and pedestrian-response verification, without disabling certificate validation or changing Unity/packages/settings. The old `BerlinWalkingRoute.json` fixture remains historical and is not the current provider sample.

### Street tiles

`RouteMapView.tileUrlTemplate` is serialized/configurable and can be empty for tests or route-only rendering. For OSM Standard tiles the correct URL is `https://tile.openstreetmap.org/{z}/{x}/{y}.png`. Requests are restricted to the current visible viewport with two concurrent requests, at most 16 displayed tiles, a bounded texture cache and seven-day disk caching. Hidden/disabled views cancel network work. Failed tiles leave route geometry visible with status feedback.

Follow the [OSMF Standard tile policy](https://operations.osmfoundation.org/policies/tiles/): visible attribution, identifying User-Agent, cache reuse, no region prefetch, bulk scraping or offline-download feature. Availability is best effort without an SLA. These are different servers and terms from `tile.openstreetmap.de`, whose independent app tile use needs separate operator consent; do not swap to that endpoint casually. Native app requests do not need to invent a browser Referer.

### Historical stage-two compatibility and validation boundary

**The stage-two work did not change the hosted `djmikelee.github.io/quad-tracker/index.html`.** The user elected to keep it after a successful compass test; stage two accepted the same legacy payload. At that inspection the old page sent heading with GPS callbacks and lacked original sensor timestamps/accuracy, so delayed heading and unknown accuracy remained possible. `Tools/PhoneTracker/` is still an unpublished replacement as of the October 12 local work. Phone-up means the top of the flat phone points forward; it is not headset-yaw tracking or a Ray-Ban wristband integration.

Unity compilation succeeded and 306 assertions passed across provider parsing/requested-endpoint validation (57, including five `MatchesRequestedEndpoints` checks), geographic progress (48), map projection/clipping (44), existing phone/compass APIs (39), Map recovery (73) and walking-page lifecycle/recovery (45). The final production provider also completed a real HTTPS request from Unity using public Berlin coordinates **52.517037, 13.388860** to **52.529407, 13.397634** (latitude, longitude): 128 geometry points, four maneuvers, 1,889.439 metres and 1,338.722 seconds. This live result and the separately saved fixture used different requested endpoints and are distinct requests, not evidence of a user journey.

The final live Unity request was repeated with `MatchesRequestedEndpoints` enabled and passed before route acceptance, returning the same 128-point/four-maneuver public route. The actual navigation panel rendered the local public-route fixture; its route overlay had 520 vertices, text/credits fit without overflow, preview zoom retained north-up orientation, phone-up mode and stale-heading fallback worked, and stale GPS retained a grey last-known marker. Automated layout checks disabled tile downloads; live street-tile loading, physical phone/Quest gesture usability, heading accuracy, walking progress, signal loss, off-route recovery and arrival still need device testing. Visual instructions are implemented; spoken turn announcements are not.

Final state: Play Mode stopped, import/compilation idle, one loaded scene saved/clean, one OVRCameraRig and one EventSystem, Map Page inactive with enabled controllers and production endpoints restored. Final Console contained four warning entries and five errors from the existing Link/OpenXR/passthrough/MRUK environment or account service, including the known MRUK camera Update teardown exception. No final Map exception was observed. Full evidence and test commands are in `Tools/MapValidation/README.md`.

## Historical stage-one validation and remaining boundaries

### Stage-one repair validation (2026-09-19)

Compass follow-up: the user reported that rotating the phone did not rotate the arrow and explicitly requested phone-relative operation. The live scene was NorthUp while receiving phone headings; this mode was saved as PhoneHeading. The old phone feed also became stale during inspection, so its required publication fixes now include responsive orientation sends and stationary GPS refresh. Updated scripts compiled; 73 Map recovery checks and 20 phone tracker tests passed. This does not establish end-to-end operation of the unpublished phone changes or physically verified compass accuracy.

Changed scripts compiled in Unity 6000.3.15f1. The public phone/target checks passed 39/39, and the Map parsing/recovery/lifecycle checks passed 73/73 in Play Mode. The actual main Map page also rejected an invalid room, reset input and room state, restored microphone focus, and hid guidance without fresh location. The phone companion passed nine simulated sensor/network tests. See `Tools/MapValidation/README.md` for repeatable commands and the precise coverage boundaries.

Windows Play Mode produced Oculus initialization and missing-microphone warnings, an account-service timeout, two MRUK Android-only camera errors, and an MRUK PassthroughCameraAccess.Update NullReferenceException during teardown (final Console: three warning entries and three error entries). No Map runtime exception was observed in the passing checks. Play Mode was stopped; the main scene is saved and clean with one camera rig and one EventSystem. These are Editor checks, not physical-device validation or a live provider test. The enhanced phone companion remains local and unpublished.

- Stage one's `SpatialAirTag` remains a straight-line compass. Stage two adds provider-backed pedestrian routing, map rendering and maneuver/proximity-arrival states as described above; physical-device acceptance remains separate. There is no obstacle avoidance, offline geocoder or spoken turn guidance.
- The name `SpatialAirTag` describes a UI metaphor. It does not connect to Apple's Find My, an AirTag, Bluetooth beacons, or Quest spatial anchors.
- Phone-relative heading has no conversion to headset yaw and needs physical compass calibration/accuracy checks. Keep the phone flat with its top pointing forward when testing this mode.
- Stage-one/initial stage-two geocoding relied on model-produced coordinates. October 12 replaces that path with Photon/OpenStreetMap place records, address review and ambiguity guards. Explicit confirmation and provider data still do not certify the correct entrance or live outdoor navigation; routing remains a separate pedestrian service.
- Legacy phone updates cannot prove original sensor age. Enhanced timestamps, independent heading updates, and phone-side reconnect/reset require deploying the prepared companion.
- The repair does not claim live location accuracy, microphone behavior, optical-gesture usability, background sensor operation, or successful outdoor navigation without physical phone/Quest validation. Record those tests separately with device, build, scenario, and result.
- `Assets/Editor/AutoSetupXR.cs` automatically switches the editor's active build target to Android when initialized. This is editor setup behavior, not a runtime assistant feature.

## Imported computer-vision sample

The separate `MultiObjectDetection` scene runs a local YOLO model through `Unity.InferenceEngine` (historical Sentis names remain in source), draws class-labelled image boxes, and raycasts into environment depth to place markers. It uses the legacy camera manager, a model/labels asset, and environment-raycast support/permissions. Controller A starts or places markers. The main assistant's camera capture script has no call into this pipeline, and this scene is not included in the current build.

See [imported scenes](../scenes/imported-samples.md) for demonstration coverage and [all assigned scripts](../scripts/camera-phone-and-samples.md) for usage references.


## Redesigned display adapters (2026-10-18)

The live Camera uses `RayBanCameraBridge` and the existing passthrough component; only fresh sensor frames can be captured into the bounded session album shared with the old picture taker. Async GPU readback is used where supported, with shutter-only synchronous readback for the existing OpenGL ES configuration. The new Maps screen leases the existing MapSearch/PhoneTether/WalkingNavigation/RouteMapView components, preserves destination review and route controls, and restores the original map renderer parent/rect on release. Opening a remembered room requires explicit Connect/Retry. The phone web tracker and its browser/background limitations remain unchanged. See the display/input integration notes and dated validation reports; actual camera pixels/GPS/Android behavior are not established by offline UI checks.

Map focus follow-up (2026-10-18): the redesigned Maps screen now treats the room/destination box as a non-interactive readout, including desktop testing. Select **Speak**, review the recognized value, then **Connect** or **Find destination**; choose **Speak** again to correct it. This supersedes the manual-entry descriptions above for the redesigned screen. The original hidden input/controller remains intact, while displayed instructions now describe speech and review. Swipes bypass the readout rather than entering TMP editing mode. See `Reports/2026-10-18-MapReadout` for the focused input regression results and verification limits.
