# MiliDesk 3.0.0

Choose from twelve original companions or skip onboarding. Try Home → Theatre to rehearse a scene and save a six-second animated GIF. Invite a second pet for the duet. In Pets → Expeditions, visit the forest together for five minutes. Tap your souvenir to display it in one of twelve rooms.

![New companions](docs/newfriends.png)

The desktop supports up to three pets at once. Six is a benchmark-only setting. You can adopt more than one pet of the same kind. Existing profiles are upgraded with a database backup. In Pets, adopt a new companion for independent memories and growth. Invite two more pets to join you on screen. Use Room to arrange furniture, or Create to edit animation frames. Desktop toys and an exclusion rectangle are available from the right-click menu. Both chat and cloud sharing of activity summaries are opt-in.

Quit older versions from the tray before upgrading and back up the full data folder. The portable ZIP includes .NET 10. The unsigned per-user MiliDesk-Setup.exe extracts to a new directory under LocalAppData/Programs/MiliDesk and creates a Start menu shortcut. Disable login startup in Settings before removing the program folder and shortcut. Personal data is kept separately. To roll back, exit the app, archive the current data folder, restore the entire pre-upgrade folder and run the matching older version.

Windows 11 x64, .NET 10 WPF, Simplified Chinese UI with English controls. Select English under 设置 and reopen the panel. Some messages and diary entries remain in Chinese. Use Workshop to switch pets, preview animations, import a local .milipack or manually check GitHub releases. See [the gallery](docs/WORKSHOP.md). This local preview includes an original animated cat, reminders, a focus timer, editable tasks and optional city forecasts. Cloud chat requires a provider-specific API key and is billed separately. Local Ollama is also supported. No credentials are required to build or test.

Run scripts/build.ps1, scripts/test.ps1 and scripts/publish.ps1 in order. Extract the full ZIP and start MiliDesk.exe. Left-click the tray icon to recall the cat. Right-click and choose 退出 to quit. Settings (设置) includes data removal. State lives under %LOCALAPPDATA%\MiliDesk. Only the personal API key and confirmed memory text use Windows current-user protection. See README.md and PRIVACY.md before enabling cloud features.

### v2.0.1

Setup follows the project version. Read-only and damaged profiles are protected. Use --measure --pets=3 --seconds=7260 --cycles=50 in a separate writable copy to capture a temporary session.

### v2.1.0

The dashboard shows current intentions and needs. Sleep, play, a focus timer and your pet's habits guide autonomous behavior. Settings can clear learned preferences.

### v2.2.0

Enable desktop seasons in Settings. Pick a simulated scene or use the clock and a fresh weather cache. Effects can be cleared for ten minutes and require no additional network access.

### v2.3.0

Adopt a second pet of the same kind under Pets → Family. IDs keep appearance, memories and progress separate. Relationships shows recent encounters for every pair.

### v2.4.0

Watch or rehearse thirty short plays in Room → Mini theatre. Save a six-second animated GIF composed from pixel art, without desktop captures or names.

### v2.5.0

Send one or two pets on six different trips. Recall them from the system tray or let them bring home postcards and souvenirs. Focus sessions can complete an expedition early.

### v2.6.0

Play Fishing, Catch, Jump and Hide and Seek under Room → Games. Each round lasts 45 seconds. P pauses and Escape quits. Focus Forest in Today tracks newly completed sessions.

### v2.7.0

Use Create → Make a companion to customize a cat or dog. Sample colors from a local image or work by hand. Export, apply the look, or adopt a new pet. The source photo stays out of the pack.

### v2.8.0

The chat tab adds monthly and yearly letters, local speech output and opt-in hold-to-talk. Dictation fills a draft only. Today adds notes, reminders, a countdown and work mode.

### v2.9.0

The community workshop ships with four examples. Online browsing, previewing, downloading and applying are separate user actions. See docs/COMMUNITY.md for the submission process.

### v3.0.0

Home now shows today's encounters, stories and trips. Explore twelve rooms, eighty interactive objects and seventeen travel souvenirs. Mili has 154 action sequences. The theatre exports 30 frames at 200 ms each. See [validation notes](docs/ACCEPTANCE-3.0.md).
