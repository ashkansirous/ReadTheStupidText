# Slice 471: Dino: a push notification when new books are out, with opt-out

**Product:** Dino

*Planned 2026-11-28 from the owner's RefineScope answers (this session). **Starts after:** Slice 470, which provides the full-screen new-books takeover the notification opens (the owner's 2026-11-28 mock turned the earlier "banner" into a takeover, Slice 470's Decisions; every "banner" below means that takeover).*

*Plan-cleanup check 2026-11-28: keep open, not started. `git grep -i firebase origin/main -- src/Dino .github tools/dino` finds nothing, so none of items 1-8 is built, and no build PR exists. Start condition Slice 470 is still `planned` on `origin/main` (it waits for the owner's banner mocks; that is 470's own record). No item waits on an outside event, and the owner's words are already under Decisions.*

**Touches:** `src/Dino/DinoReader.App/DinoReader.App.csproj`, `src/Dino/DinoReader.App/Platforms/Android/` (manifest, `MainActivity.cs`, `google-services.json` (new)), `src/Dino/DinoReader.App/Platforms/iOS/` (`Info.plist`, `Entitlements.plist`, `AppDelegate.cs`, `GoogleService-Info.plist` (new)), `src/Dino/DinoReader.App/NewBooks/` (new, Slice 470; the push parts), `src/Dino/DinoReader.App/StorePage.xaml.cs`, `src/Dino/DinoReader.App/SettingsPage.cs`, `src/Dino/DinoReader.App/SettingsRows.cs`, `src/Dino/DinoReader.App/Resources/`, `.github/workflows/dino-new-books-push.yml` (new), `tools/dino/new-books-push/` (new), `PRIVACY.md`, `site/dino/privacy.html`, `tests/Dino/DinoReader.Tests/`.

## Why

Families should hear about new books even when they don't open the app. The owner wants to send the notification and was worried about cost. Firebase Cloud Messaging is free with no message limit, and it also carries iPhone notifications through Apple's service.

## Decisions (owner, 2026-11-28, this session)

**Decisions (user, 2026-12-05):** asked whether the Kids category (Slice 504) blocks Firebase push or analytics, the owner answered: "firebase push is irrelevant to tracking! shut up and implement it". So this slice is built as planned: Firebase push is not tracking, and it does not wait on Slice 504's audit. Never re-ask this.

- **Firebase push** (owner: "firebase push"). This was chosen over a free daily check inside the app after being told that the privacy page and the store privacy forms would need updating.
- **Ask only inside the grown-up area** (owner: "agreed"). There is one gentle offer the first time a grown-up opens the Store, and a "Tell me about new books" switch in Settings that turns it off at any time. The phone's own permission pop-up appears only after the grown-up says yes, so a child never sees it.
- **Opening the notification always shows the takeover** (Slice 470's full-screen new-books page, no grown-up lock) for the books it announced: from a cold start, from a warm start, and even if it was already seen (owner: "clicking on push notification should still open the banner even if visited once"; the owner's 2026-11-28 mock made that banner a full-screen takeover, and the mock supersedes the word "banner").
- Android and iOS. The Windows head gets the takeover only (owner: agreed in RefineScope Q1).

Decided by this session (not the owner's words):

- Phones join a **topic**, so the server keeps no list of phone tokens and Decision 140's "no per-device profile on our side" holds. The app moves to the new topic when the app language (or, below, the time zone offset) changes. That way the notification is in the app's own language.
- ~~The owner sends a notification by running a GitHub workflow by hand.~~ Superseded by the owner's 2026-12-03 decisions below. The words come from a 15-language strings file in the repo.

Owner, 2026-12-03, RefineScope:

- **At most one notification every 7 days, sent automatically each week** (owner: "the notifications also should only be sent every 7 days", then "weekly automatic send"). A scheduled job runs weekly and sends only if books came out since the last send; a quiet week sends nothing. A book released mid-week goes out in the next weekly send.
- **At 5 p.m. in each family's own time** (owner: "IF we have people's timezone, I prefer to send them at 5p.m their time"). The server has no time zones today (topics only). Decided by this session, to keep no per-device list: the topic name carries the phone's UTC offset as well as the language, `dino-new-books-<lang>-<offset>` (offset in 15-minute steps, e.g. `p0100`, `p0530`, `m0500`). The app re-checks its offset at every start and moves topic if it changed (summer time, travel). The weekly job fixes the batch once, then runs every 15 minutes through the day and sends to each topic when it is 17:00 there, so each topic gets one message that week. Day: Saturday (this session's suggestion, the owner did not object). A phone that has not opened the app since a summer-time change gets it an hour off.
- **Tapping the notification restarts the 7-day takeover wait** (Slice 470 Decisions, 2026-12-03).
- **The setting to turn notifications off** (owner: "we also need to add a setting for people who want to disable the notifications") is the "Tell me about new books" switch in Settings, already in item 5.
- The notification carries that release time, and tapping it opens Slice 470's takeover "for books since <time>" (that entry point ignores "last shown").

## Work

- [ ] 1. **Policy check before code.** Run `web-research` on two questions: (a) Google Play Families policy for Firebase Cloud Messaging in a children's app (is FCM on the self-certified Families SDK list, and what does the Data safety form need), and (b) Apple's rules for push in an app for children. Write the answers here. If either one forbids it, stop and ask the owner one plain question.
- [ ] 2. **Firebase project.** Create the Firebase project and the Android and iOS apps by tool (`firebase` or `gcloud` CLI), and commit the two config files. Upload the existing Apple push key (the Lets-Call-Mom Apple setup, `reference-apple-and-asc`) to Firebase. Store the service-account key used for sending through `manage-secrets`, and add it as a GitHub secret. Any step no tool can do goes to the owner as one step with its deep link.
- [ ] 3. **App side, Android.** Add the Firebase Messaging binding for .NET 11 MAUI (check with context7 first). Subscribe to the topic only after a yes. Add the notification channel "New books". A tap opens `MainActivity` with the release time, cold or warm, and shows Slice 470's takeover.
- [ ] 4. **App side, iOS.** The same as Android: APNs entitlement, permission asked only after the yes, topic subscription, and the tap handled in `AppDelegate`, cold or warm, showing the takeover.
- [ ] 5. **The ask and the switch.** On the first Store open, show a gentle one-time offer (words from the app, in the app language; "no" is final until the switch is used). The Settings switch "Tell me about new books" subscribes or unsubscribes and deletes the Firebase token when turned off. If the phone permission is denied, the switch explains how to turn notifications on in the phone settings.
- [ ] 6. **Sender.** `dino-new-books-push.yml`: a `schedule` every 15 minutes from Saturday 03:00 to Sunday 05:00 UTC (Saturday 17:00 runs from UTC+14 to UTC-12) plus `workflow_dispatch` with a dry-run option and a test-topic option. The first run of the week fixes the batch: books whose `addedAt` in the live `/api/stories` is after the last send time; none means nothing is sent that week. Each run sends one message through the FCM HTTP v1 API to every `dino-new-books-<lang>-<offset>` topic where local time has just reached 17:00 and that has not had this week's message. The last send time and the per-topic progress are saved where the job can read them next run (worker KV or a repo variable; pick by tool). It never sends twice in 7 days. Add a `tools/dino/new-books-push/` script plus the strings file, with unit tests for "which topics are due now" and "is there a batch".
- [ ] 6a. **App topic by offset.** The app subscribes to `dino-new-books-<lang>-<offset>` and, at every start, unsubscribes from the old topic and subscribes to the new one if the language or UTC offset changed. Unit-test the topic name, including half-hour and negative offsets.
- [ ] 7. **Privacy.** Update `PRIVACY.md` and `site/dino/privacy.html`: what Firebase receives (a device token held by Google, the topic, which names the app language and the phone's time zone offset) and nothing else. Update the Play Data safety form and the App Store privacy answers by API where one exists, else name each console page with its deep link. Keep the AndroidManifest and Info.plist comments in step with this.
- [ ] 8. **Tests and flows.** Unit tests for the tap-to-takeover hand-off and the switch state. Add a Debug hook that fakes a notification tap, and a scripted flow `new-books-push-tap` (cold and warm, the takeover shows even after it was seen).

## Verification

- Unit tests, plus `new-books-push-tap` on the emulator and an iOS simulator.
- A real dry run, then a real send to a test-only topic, received on the S21 and an iPhone.
- Turning the switch off and sending again: no notification arrives.
