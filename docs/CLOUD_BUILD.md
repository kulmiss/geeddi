# Build the APK in the cloud

GitHub can run Unity and build a test APK after every push, so no PC has to stay awake.
It needs your Unity licence once, stored as three **secrets**. Secrets are encrypted and never
shown in logs, also on a public repository.

## One-time setup (about 5 minutes)

1. On a PC where Unity is signed in, find the licence file:
   `C:\ProgramData\Unity\Unity_lic.ulf`. Open it in Notepad and copy all of the text.
2. On GitHub open the repository, then **Settings > Secrets and variables > Actions > New repository secret**.
3. Add these three secrets:

   | Name | Value |
   |---|---|
   | `UNITY_LICENSE` | the whole text of `Unity_lic.ulf` |
   | `UNITY_EMAIL` | the email of your Unity account |
   | `UNITY_PASSWORD` | the password of your Unity account |

4. Open the **Actions** tab, choose **Build Android test APK**, and click **Run workflow**.

## Get the APK

When the run is green, open it and download **Geeddi-test-apk** at the bottom of the page.
Unzip it, copy `Geeddi.apk` to the phone and install it. Android will ask to allow installs from
this source.

The APK is signed with a debug key. It is for testing only, not for Google Play.
The first build takes 20 to 40 minutes. Later builds are faster.

Background: the build uses [GameCI](https://game.ci/docs/github/activation).
