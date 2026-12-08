# Manual acceptance checklist

Run this list on an emulator or phone after the app works (README "Run it", steps 1 to 7). A build does not prove a system-browser session, SQLite durability or accessibility, so every box below is a manual check. Nothing in this list has been run yet.
Screens: S1 Session check; S2 Login; S3 Teams; S4 Projects; S5 Task list; S6 Task detail; S7 Create or edit task; S8 Conflict sheet; S9 Settings; S10 Sync queue.

## Before you start
1. Backend, Keycloak and PostgreSQL are running: README "Run it", steps 1 to 3 (project name `mobile-flutter`). One backend at a time on port 8000.
2. The emulator (or USB phone) is listed by `adb devices`, `adb reverse tcp:8180 tcp:8180` is done, and `flutter run --dart-define-from-file=config/dev.json` runs in the app `code` folder (USB phone: also `adb reverse tcp:8000 tcp:8000` and `config/usb.json`). Use an image with Chrome (Google APIs or Google Play); the Flutter Doctor desktop-Chrome warning is unrelated.
3. Only one build of the app is installed (`com.code101.tasks.flutter`; it claims the OAuth scheme `com.code101.tasks`). Uninstall older builds with `adb uninstall com.code101.tasks.flutter`.
4. Seed users (disposable): alice `alice-local-fake`, bob `bob-local-fake`, carol `carol-local-fake`. Type passwords in the browser only.
5. Emulator API traffic goes to `10.0.2.2:8000`, the emulator's alias for your computer. Keycloak goes to `localhost:8180` through the reverse tunnel so the discovery issuer and the token issuer are identical. A phone has no `10.0.2.2`, which is why it uses `config/usb.json`.
6. To test against another backend, stop the Python project first (README "Stop and clean up"), start the other backend the same way, then in Settings choose its label, **Apply backend** and **Test connection**.

## S1 Session check and S2 Login (M-05 to M-09, M-26)

- [ ] Cold launch without tokens: S1 goes to S2; cancelling the browser returns to Login without an error message.
- [ ] Sign in as `carol` in the browser. The app has no password field and no password grant.
- [ ] Successful PKCE returns to S3 Teams. The requested scopes are `openid profile email offline_access tasks:read tasks:write`; there is no admin scope and no client secret.
- [ ] Wait more than six minutes, then open another screen. The access token (5 minutes) refreshes without a second browser login. Check rotation by behaviour; never log tokens.
- [ ] In the Keycloak admin console (http://localhost:8180, user `kcadmin`, password `kcadmin_local_only` from `.env`) sign out the session of `carol`. The next rejected refresh returns to Login and keeps pending writes.
- [ ] Make the issuer unreachable instead of revoking the session (in the backend folder: `docker compose -p mobile-flutter stop keycloak`): cached screens and the queue stay available. A temporary outage is not proof that the identity is invalid. Start it again with `docker compose -p mobile-flutter start keycloak`.
- [ ] While signed out, open a task link; after sign-in the app must show that task (S6), not always Teams. Run, with a real task UUID in place of TASK-ID: `adb shell am start -a android.intent.action.VIEW -d "code101-tasks-flutter://app/tasks/TASK-ID" com.code101.tasks.flutter`. Repeat with the app cold (force-stopped), running, and after cancelling the browser.
- [ ] Settings > sign out without deleting offline data: the Keycloak browser session ends, tokens leave secure storage, and the queue survives. If browser sign-out cannot finish, the app must not claim it ended the provider session.
- [ ] Sign in as the same user and sync. Try another user with a nonempty queue: the previous user's cached work must not appear and must not be sent.
- [ ] Sign out again with "Also delete offline data": all cached records and pending writes are gone on the next launch.

## S3 Teams, S4 Projects, S5 Task list (M-10, M-11)

- [ ] alice (admin) and carol both see Platform Team and Mobile Team. Check search, loading, empty and error states.
- [ ] Open a team, check Projects and the archived toggle, go back without losing navigation.
- [ ] Open a project, filter by two statuses, change the sort, pull to refresh, load another page. The client sends repeated `status` parameters and copies `page.nextCursor` unchanged.
- [ ] The page size is 25 and the seed data is smaller. Create enough tasks with the **New task** button or the backend's `scripts/call.py` (see the backend README) to get a second page; do not claim pagination because seed tasks appeared.

## S6 Task detail, S7 Create or edit task, S8 Conflict sheet (M-12 to M-14, M-16, M-17)

- [ ] Every task field is readable, including empty assignee, due date, completedAt, version and timestamps.
- [ ] Add a comment: it appears at the end. Delete a comment as its author; another member does not see the delete control.
- [ ] Create a task: title length 1 to 200, description at most 10000; try an empty title, an invalid UUID and an impossible date. A comment body is 1 to 2000 characters.
- [ ] Double-tap Save once on an unchanged form: one task is created.
- [ ] Edit only the due date, then clear it: the request body contains `"dueDate": null` (not an omitted field) and `If-Match` is the original version in quotes.
- [ ] Complete a task: status becomes `done` and the server sets `completedAt`.
- [ ] Edit the same task from two places. The stale edit gets 412 and opens S8. Choose "Mine" for one field and "Theirs" for another; the retry uses the latest server version. "Take all theirs" drops the local patch.
- [ ] Trigger 422 with an invalid value. A failed queued task offers **Edit** and shows pointer-keyed field errors; a corrected rejected write is sent with a fresh key.
- [ ] Trigger 429 in a controlled session (many quick refreshes); check both integer and HTTP-date `Retry-After`: the client does not resend before the deadline. Unknown problem types show the `title`, not a raw exception.

## S9 Settings and S10 Sync queue (M-15 to M-21)

- [ ] **Test connection** calls `/health` then `/v1/me`; check the database state, display name, roles and scopes. The backend labels are presets for the same address.
- [ ] Airplane mode and a cold start (force-stop, then open the app): cached Teams, Projects and loaded tasks stay readable even after the access token expired. A failed network refresh does not erase the cache.
- [ ] While offline queue one create, one edit, one complete and one comment. The offline banner announces its state and pending count, offers **Sync now** and opens the Sync queue.
- [ ] Force-stop the app while it has queued writes, relaunch, reconnect: no write disappears and a replay does not duplicate a create. Repeat the force-stop 20 times before you rely on the durability claim.
- [ ] Queue edits for two tasks and put one in conflict: the other task drains; later writes of the conflicted task wait in order.
- [ ] A synced create replaces its temporary id with the server id; its comments, later writes and cached list membership follow.
- [ ] Retry a transient failure, resolve a conflict, and discard a task chain. Discard also discards that task's dependent local changes; it does not undo a server write.
- [ ] Leave the app in the background with queued work. WorkManager runs network-constrained work at most every 15 minutes and the system may delay it. Test battery restrictions and secure-storage access after a reboot.

## Accessibility and locale (M-22, M-23)

- [ ] TalkBack: go through S1 to S10 in reading order; check icon labels, text labels, error announcements and the offline live region.
- [ ] Accessibility Scanner (Google Play): touch targets are at least 48 x 48 dp and contrast is adequate on all ten screens.
- [ ] In Android Settings > Accessibility set the font size and the display size to their largest values (menu names differ by Android version): no clipped text in forms, chips, navigation or modal choices.
- [ ] Set a non-English device language: dates and numbers follow it; texts fall back to English. Names, server content, product names and ids are data, not translated labels.
- [ ] Status stays understandable without colour. Check portrait, landscape and the keyboard open.
- [ ] Measure cold start to cached Teams (target under 2 seconds) and first task page (target under 1 second) on your device; write down your own numbers.

## Build and ship (M-03, M-24, M-25)

- [ ] Run the chapter 05 build commands and `python tool/check_artifacts.py` (and `--release` after the release build).
- [ ] Build the release bundle with real HTTPS addresses and your own upload key (chapter 05). `config/release.example.json` cannot reach a real service by design.
- [ ] The release build does not accept HTTP and has no debug `networkSecurityConfig`.
- [ ] `android:allowBackup` is false, and no token appears in SQLite, preferences, logs, screenshots or crash reports.
- [ ] `git ls-files -- '*.jks' '*.keystore' 'android/key.properties'` prints nothing in your own app repository. A bundle signed with the debug key is NOT FOR STORE.
- [ ] Repeat the happy path against the ASP.NET, Python and Go backends separately, each after it reports `18 passed, 0 failed` from `scripts/conformance.py`.

## Clean up
Follow README "Stop and clean up": stop `flutter run` with `q`, `adb reverse --remove-all` (only on your own device), `adb uninstall com.code101.tasks.flutter`, stop the emulator you started, then `docker compose -p mobile-flutter down -v --remove-orphans --rmi local` and delete `.env` in the backend folder.
