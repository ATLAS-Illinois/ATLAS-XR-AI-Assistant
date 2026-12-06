# Future-intern handoff

Prepared December 6, 2026. This describes the standalone project in this folder. Source configuration, a successful build, and a successful physical-headset test are different evidence; this document is not a new device-test record.

## Choose the right project

- Use **this folder** with **Unity 6000.3.15f1** for the updated standalone Assistant. Its only enabled build scene is [`Assets/Scenes/UI Quest Display.unity`](<Assets/Scenes/UI Quest Display.unity>).
- The repository's [`XR_AI_Assistant-main`](../XR_AI_Assistant-main/) folder is the original **6000.0.41f1** prototype. Do not open it with the newer Editor just to follow these instructions.
- The campus environment, local landmark routes, game tutorials and later Quad-specific fixes belong to [ATLAS VR Quad Games](https://github.com/ATLAS-Illinois/ATLAS-VR-Quad-Games/tree/main/source/app). They are not automatically present in this standalone copy. Port shared improvements deliberately and test both projects.

## Reproduce the development setup

1. Install Unity **6000.3.15f1** through Unity Hub, including Android Build Support, Android SDK/NDK Tools and OpenJDK. Install Git, Python 3 and the [NuGetForUnity CLI **4.5.0**](https://github.com/GlitchEnzo/NuGetForUnity#restoring-nuget-packages-over-the-command-line).
2. From **this project folder**, before opening Unity, run:

   ```powershell
   python Tools/restore_packages.py
   ```

   If necessary, pass `--cli "path/to/nugetforunity"`. This restores the versions pinned in [`Assets/packages.config`](Assets/packages.config) and applies [`Tools/NuGetImportSettings`](Tools/NuGetImportSettings/) templates. Keep those templates: they preserve Android ARM64 Speech library import settings and the .NET analyzer settings required by a clean checkout. `Assets/Packages` is generated and intentionally ignored.
3. Add this folder in Unity Hub. Let package restore, asset import and compilation finish; inspect the Console before changing settings. Open the main scene above. Retain the checked-in package manifest and lockfile: Core/MRUK/Interaction are **207.0.0**, while the All-in-One dependency set includes Audio **85.0.0** and Voice **85.0.1**. Do not update every package to a matching number.
4. Preserve the existing **Built-in Render Pipeline**, linear color space and **Oculus XR Plug-in 4.5.2**. Reuse the scene's rig, eye cameras, audio components, EventSystem and optical gesture references. Do not run a broad setup/fix-all tool or add another rig to repair an isolated problem.
5. For standalone acceptance, select Android in Build Profiles and confirm the enabled scene. Configure developer access and authorize USB debugging inside the headset; a working Quest Link connection alone does not establish deployment access. Follow [Meta's device/software setup instructions](https://developers.meta.com/vr/documentation/unity/unity-software-setup/) if needed. Record the Editor, commit, APK and headset OS used for each test.

## What this version implements

The saved scene enables `RayBanDisplayShell.previewEnabled` and `liveFeaturesEnabled`. “Preview” is the redesigned shell's historical field name; its six live adapters run in Play Mode. Edit-mode sample content does not prove a service is connected.

| Area | Current behavior and boundary |
| --- | --- |
| Display and input | Three dashboard pages and a scrolling twelve-app launcher. Right-hand optical microgestures move focus/select; existing pinch-and-twist controls adjust Camera zoom and Music volume. This is a Quest UX recreation, not native glasses or wristband support. |
| Desktop preview | In Play Mode, Space reveals/selects, U/H/J/K move up/left/down/right, and Escape goes back/hides. No headset is needed for layout checks; camera, physical gestures and Android behavior still need a Quest. |
| Assistant | Wit speech recognition → Gemini text/image request with optional Google Search grounding → readable answer and Wit speech. Closing/stopping cancels work and releases idle microphone capture. Long-response speech uses buffering and failure handling; service access and physical playback require fresh validation. |
| Camera and Photos | Live passthrough-camera capture and digital zoom. Photos keeps up to **24 images in RAM for the session**; it does not persist them across restarts. Missing camera input should report unavailable rather than substitute a sample image. |
| Captions | Azure recognition/translation with English, Spanish, Chinese, Korean and Japanese selections. These are text captions, not translated speech synthesis. |
| Music and settings | Local bundled tracks with playback, track selection and volume controls. App volume, UI brightness, shortcuts and display visibility are connected; they do not control the Quest's system volume/brightness or a phone's music player. |
| Maps | Phone GPS/heading over PieSocket; AI-assisted place wording feeds Photon/OpenStreetMap lookup. Provider coordinates, explicit destination review and walking routes are retained. The displayed room/destination field is speech-driven and display-only. This is real-world phone-assisted navigation, not Quad's local landmark graph. |
| Sample/unimplemented features | WhatsApp, Instagram, Messenger, Messages, Calls and notifications are local samples, not authenticated accounts or actual messages/calls. **Audio only** and **Do not disturb** are not connected in this version. Tutorials contains **three local gesture tips**, not Quad's game guide or its first-launch onboarding. |

The main UI entry points are [`QuestDisplayUI.cs`](Assets/Scripts/QuestDisplayUI.cs) and [`Assets/Scripts/RayBanDisplay`](Assets/Scripts/RayBanDisplay/). Use [`.agent-docs/index.md`](.agent-docs/index.md) for the scene/system map. Those pages include dated history and references to reports that may not ship here; newer source and this release's media replacements supersede older inventories or test claims.

## Services, credentials and costs

Choose **ATLAS VR → API Setup** to create your own ignored `Assets/Resources/API_Secrets.asset`. Configure only the features you intend to use.

| Service | Purpose and handoff requirement |
| --- | --- |
| Gemini | Assistant reasoning, camera recognition, optional Google Search and destination wording. Confirm the configured model IDs, API/project access, quota and billing in the team's own account. A paid usage tier is not a promise of free requests. |
| Meta Voice / Wit | Assistant recognition, map dictation and speech output. Configure the recognition and TTS applications through Meta Voice tooling. Published Wit token fields are blank; populated tracked configuration assets must remain out of commits. |
| Azure Speech | Captions/translation; supply the team's subscription key and matching region. |
| PieSocket | Phone/headset relay; both sides must use the matching host/path, client key and room. Establish a maintained account and usage limits. |
| Public map/image services | Photon place lookup, TrailSplits walking routes, OpenStreetMap tiles and Wikipedia thumbnails. Preserve attribution, request limits and caching; review provider terms/availability before wider deployment. |

Repository ownership does **not** transfer these accounts, billing, app permissions or quotas. Never paste credentials into issues, screenshots, docs or logs. Ignoring a Unity Resources asset keeps it out of Git, **not out of an APK**. Before distributing configured builds, replace privileged client-side credentials with an appropriate backend or short-lived credential design. Camera images, speech and location may reach their respective providers when those features are used.

The published media deliberately replaces the local project's original songs, covers and Windows fonts. Preserve the approved assets, `.meta` GUIDs and [`ThirdPartyNotices`](ThirdPartyNotices/); do not reintroduce private media while copying later changes.

## Phone companion: a separate deployment

[`Tools/PhoneTracker`](Tools/PhoneTracker/) contains companion source and offline tests. Unity currently directs users to **https://djmikelee.github.io/quad-tracker/**. Adding these files to this repository does **not** publish them or establish that the hosted site uses this version.

Follow its [deployment README](Tools/PhoneTracker/README.md): publish over HTTPS and generate an ignored `config.js` from `config.example.js` using only browser-publishable relay configuration. Assign a hosting maintainer separately. Change the Unity instructions/contact URLs only when the replacement deployment is ready and verified.

Both devices need internet access to the relay; they do not need the same Wi-Fi network. Keep the phone page visible and unlocked. The companion supports wake-lock requests and fresh-sample recovery on returning to the foreground, **not reliable GPS while the phone is locked**. A full reload requires Start again. Native background location remains separate work.

## Verification before handing over a build

1. **Clean checkout:** restore packages, import and compile without new errors. Confirm scene references and no duplicate active rig/EventSystem/AudioListener. Record unrelated warnings separately.
2. **Offline checks:** run `node --check Tools/PhoneTracker/tracker.js`, `node --check Tools/PhoneTracker/app.js`, and `node --test Tools/PhoneTracker/tracker.test.cjs`. Follow [`Tools/MapValidation/README.md`](Tools/MapValidation/README.md) for fixture-based Unity checks; avoid repeated live map requests.
3. **Speech harness:** see [`Tools/SpeechValidation/README.md`](Tools/SpeechValidation/README.md). It uses .NET 10 and discovers the installed Voice SDK in `Library/PackageCache`. If that cache is absent or ambiguous, restore Unity packages or select the pinned SDK explicitly with `-p:VoiceSdkDirectory`. A harness pass is not an audio-device test.
4. **Editor/Link:** exercise navigation, scrolling, Back, settings and the live adapters. Check long/short answers, Stop/close/reopen, Music/Assistant transitions and Captions/Assistant transitions. Desktop sample views cannot validate actual camera capture or cloud responses.
5. **Standalone Quest 3:** test physical gestures and twist; fresh Camera capture → Photos; multilingual text; microphone shutdown; speech completion/failure; app pause/resume. Record any external-microphone/Meta-AI interaction separately rather than assuming it is fixed by app changes.
6. **Outdoor Maps:** verify room recovery, destination names/addresses including ECEB and Alma Mater, exact destination review, heading, turns, arrival, recalculation and phone lock/network-loss recovery. Do not treat a route loading successfully as proof of endpoint accuracy or safe access.

For each result record **date, commit/build, device/OS, scenario, observed result and remaining limitation**. Historical counts in old docs are not a new run. Save intentional changes and stop Play Mode after testing.

## Ownership and next maintainer

The team's designated maintained repository is [ATLAS-Illinois/ATLAS-XR-AI-Assistant](https://github.com/ATLAS-Illinois/ATLAS-XR-AI-Assistant). It uses the existing organization-owned fork; transferring the original repository is no longer the handoff plan. [DJMikeLee/ATLAS-XR-AI-Assistant](https://github.com/DJMikeLee/ATLAS-XR-AI-Assistant) remains the original development history and personal portfolio copy.

For a new checkout:

```powershell
git clone https://github.com/ATLAS-Illinois/ATLAS-XR-AI-Assistant.git
cd ATLAS-XR-AI-Assistant/XR_AI_Assistant_6000_3_15
```

Then follow the package restore and Unity setup instructions above. For an existing Git clone, inspect `git remote -v` and point its contribution remote to the ATLAS repository; changing the remote URL does not copy commits or merge branches. Do not initialize or reset an unrelated working Unity folder to change repository ownership.

Before completing the handoff, an ATLAS maintainer with write access must merge [the initial sync PR](https://github.com/ATLAS-Illinois/ATLAS-XR-AI-Assistant/pull/1) from the latest personal repository and verify the organization copy contains this handoff and the current project. Forks do not automatically receive later upstream commits. After that sync, create branches and send future pull requests to **ATLAS-Illinois/ATLAS-XR-AI-Assistant**, with an ATLAS maintainer reviewing and merging them. Review any later upstream sync against the team's changes; do not overwrite organization work to match the personal copy.

Assign repository and service administrators, confirm the phone site's deployment owner, and share secrets through an approved private channel. Keeping the GitHub fork does not move the separately hosted `https://djmikelee.github.io/quad-tracker/` website or transfer API accounts. Repeat a clean-checkout build from the organization repository. Keep this project separate from Quad Games, preserve teammates' work, and include both projects' acceptance results whenever porting a shared fix.
