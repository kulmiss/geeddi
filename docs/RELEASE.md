# Releasing Geeddi on Google Play

Rules below were checked on 23 December 2026. Google changes them, so open the links again before you upload.

## What only you can do

1. **Developer account.** Create it at [play.google.com/console](https://play.google.com/console) and pay the one-time fee.
2. **Closed test.** A personal account created after 13 November 2023 needs **at least 12 testers for 14 days in a row**
   before the game can go public ([rule](https://support.google.com/googleplay/android-developer/answer/14151465)).
   Start collecting testers early. This is usually the slowest step.
3. **Somali text.** Fill the empty side of the table in `Assets/_Geeddi/Scripts/Core/Loc.cs`. An empty line shows English.
4. **App id.** It is `com.kulmiss.geeddi`. It can never change after the first upload.
   To change it now, edit `ApplicationId` in `Assets/_Geeddi/Editor/GeeddiProjectSetup.cs`, then run **Geeddi > Set Up Project**.
5. **Signing key.** In Unity: **Edit > Project Settings > Player > Android > Publishing Settings > Keystore Manager**.
   Keep the file and its passwords somewhere safe outside this repository. Without them you cannot update the game.

## What still needs code

**Payments.** World 1 is free and the other worlds need one purchase, but real payments are not connected.
They need a product in the Play Console first. Then:

1. Create a one-time product in the Play Console, for example `unlock_all_worlds`.
2. Install Unity's **In-App Purchasing** package. It must use Google Play Billing Library **8 or newer**;
   version 9 is needed from 31 August 2027 ([rule](https://developer.android.com/google/play/billing/deprecation-faq)).
3. Connect it in `Assets/_Geeddi/Scripts/Core/Store.cs` (`Buy` and `Restore`) and set `TestMode` to `false`.

While `TestMode` is true, "Unlock all worlds" opens everything without paying, and the release build refuses to run.

## Rules for this game

- **Android version:** new apps must target **Android 16 (API 36)** or higher ([rule](https://developer.android.com/google/play/requirements/target-sdk)).
  The project uses the newest Android SDK installed with Unity, so check that it is 36 or higher.
- **Children:** the players are 9 to 15, so choose those ages in **Target audience and content** and follow the
  [Families policy](https://support.google.com/googleplay/android-developer/answer/9893335).
  Geeddi's own code has no ads, accounts, analytics or online features, and saves only on the phone.
  Check the final app's permissions too, because Unity or the payment package can add some.
- **Privacy policy:** you need a public web page with one. Say what is true: the game itself collects nothing,
  and Google handles the payment.

## Making the file

1. **Geeddi > Run Self Test** must end with `PASS`.
2. **Geeddi > Check Release Readiness** lists anything missing in the Console.
3. **Geeddi > Build Google Play Release (.aab)** writes `Builds/Android/Geeddi.aab`.
4. Upload it to a **closed test** first.
