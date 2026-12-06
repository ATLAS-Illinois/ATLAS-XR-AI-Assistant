# ATLAS XR AI Assistant

The ATLAS team's designated repository is [ATLAS-Illinois/ATLAS-XR-AI-Assistant](https://github.com/ATLAS-Illinois/ATLAS-XR-AI-Assistant). Use that repository for future team development and pull requests. [Mike Lee's personal repository](https://github.com/DJMikeLee/ATLAS-XR-AI-Assistant) retains the original development history and portfolio copy.

**Initial handoff:** [ATLAS sync PR #1](https://github.com/ATLAS-Illinois/ATLAS-XR-AI-Assistant/pull/1) must be merged before the organization copy contains the current project below. While it is pending, the [personal repository's current project](https://github.com/DJMikeLee/ATLAS-XR-AI-Assistant/tree/main/XR_AI_Assistant_6000_3_15) remains available.

This repository contains two versions of the standalone XR AI Assistant developed by Mike Lee during his ATLAS internship. It combines a head-following display, hand gestures, speech, camera capture, captions and navigation. In a separate internship project, Mike integrated the assistant into the team's existing VR Quad Games environment.

| Unity Editor | Project | Starting point |
| --- | --- | --- |
| `6000.3.15f1` | [Standalone XR Assistant](./XR_AI_Assistant_6000_3_15/) | Follow the [package restore and setup instructions](./XR_AI_Assistant_6000_3_15/README.md#open-the-project), then open `Assets/Scenes/UI Quest Display.unity`. |
| `6000.0.41f1` | [Original prototype](./XR_AI_Assistant-main/) | Use this folder to open the spring 2026 version with its original Editor. |

Future interns should start with the [current project handoff](./XR_AI_Assistant_6000_3_15/HANDOFF.md). The current project also includes its [system documentation](./XR_AI_Assistant_6000_3_15/.agent-docs/index.md), [phone tracker source](./XR_AI_Assistant_6000_3_15/Tools/PhoneTracker/README.md), and offline regression tools. The companion website is a separate deployment; adding its source here does not update the live site.

- [Watch the standalone XR Assistant on Quest (1:52)](https://drive.google.com/file/d/14VkNlp4TPfb2MTzds4N-zVcVBFm-oaiY/view). The recording shows the assistant describing a passthrough view, accepting a spoken room code and previewing a walking route to Alma Mater.
- [Watch the Quad Games integration (1:23)](https://drive.google.com/file/d/1Jg1TZFV_z-VuFGtRlTHIT5KdVmxVSCJ8/view). A player chooses Archery and follows the route across the virtual campus. The [ATLAS Quad Games repository](https://github.com/ATLAS-Illinois/ATLAS-VR-Quad-Games/tree/main/source/app) contains the campus scene and its Unity versions.
