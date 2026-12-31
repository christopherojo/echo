# 006 · Customs machine

[Guard](Brace.png) · [Rear bell](Wake.png) · [Bash](Bash.png) · [Interrupted](BellStagger.png) · [Down](Shutdown.png) · [Rig](CustomsMachine.blend) · [Generic FBX](CustomsMachine.fbx)

Place at (12,0.75,365.5) facing arriving players. Stationary sentry, rotate wrapper in Unity and lock facing during attack. Nine bones, rigid weights, no applied root motion. One mesh and five FBX takes checked for duration and moving torso after reimport. Blender frames start at 1 at 30 fps.

- Wake 1–43 once on approach. No contact damage. Brace 1–31 loops.
- Bash draws back by 13, holds through 19, strikes at 23 (0.733 s), recovers to 46. Match the real shield face to the hit volume before enabling damage. Cancel damage on interruption.
- BellStagger 1–58. Follow Bell bone for the receiver. A rear replay hit or partner flank opens the shield through frames 14–34. Keep heavy break available.
- Shutdown 1–56. Disable attack and targeting immediately. Hold final frame and open shortcut. Keep the bell attached.

Compare with [concept](../../../../docs/splashart/39-customs-machine.png). First pass uses rigid feet and a single arm segment per side. Check for shoulder clipping, shield grounding, pivot sliding and rear visibility in the shared camera. No walking clip. Rebuild via Blender 4.2 background build.py.
