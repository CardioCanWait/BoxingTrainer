# Localization, Where applicable
- Inspect localization related architecture rules
- Check ignored files in the localization related tests, so that you dont produce unneeded resources
- Be sure to provide proper context info for translation of every string key, either in dedicated attribute of resource file or at least as a comment
- This applies to every resource location, not only AppResources.resx: Android strings.xml, widget/provider strings, and any other user-facing resource source must also carry translator context
- Every translatable base resource requires `ccw-localization-max-chars: N` alongside its translator context. `N` is a positive maximum count of Unicode text elements and the architecture rule enforces it against the source and every localized value.
- Choose source wording that fits its actual UI before recording the limit. Translate within that limit using concise equivalent wording or established abbreviations while preserving meaning and placeholders; flag any language where a faithful translation cannot fit.
- Mark truly invariant RESX strings with `ccw-localization-invariant:`; Android strings that must not be localized should use `translatable="false"`.
- For Android widget/local platform UI, do not leave user-facing literals in .axml layouts or widget UI update code; use Android string resources instead
- If a resource string is invariant brand text, keep the same value across all locales and mark it as non translatable when the platform supports that (for Android strings.xml use translatable="false")
- For localized Android strings.xml files, keep the same set of keys as the base values/strings.xml file
- create localization files for all of the following languages: 
English,Spanish,Portuguese (Brazil),French,German,Japanese,Korean,Chinese (Simplified),Chinese (Traditional),Arabic,Indonesian,Turkish,Vietnamese,Thai,Hindi,Italian,Dutch,Polish,Ukrainian,Russian,Malay,Filipino,Czech,Romanian,Greek,Swedish,Danish,Norwegian,Finnish,Hebrew

# People images (Home cards, store and page assets)
- The Cardio Can Wait main page lives in the pages repository (`~/repos/apps/pages`; run `git fetch` and read `origin/master`, the local checkout can lag). The Boxing Trainer sub page is `boxingtrainer/` there, and `boxingtrainer/assets/` holds the existing people images (`focus-athletes.webp`, `discipline-training-v2.webp`, `shadowboxing.webp`, `boxing-hero.jpg`). Use them as the style reference for any new people image.
- Brief for generated people images: athletic people of both genders in UFC or Muay Thai competition outfits (black fight shorts with gold trim, sports tops, boxing or MMA gloves), in a dark moody gym with cool blue rim light and haze.
- Never put brand names such as UFC in the prompt: the model prints the logo on the clothes. Ask for "plain black MMA competition fight shorts with gold side stripes and no lettering" and check every result for text or logos before using it.
- Generate through an OpenRouter image model, with the API key read from the macOS Keychain only (service `openrouter-tts`, account `openrouter-api-key`; never print it); ask the user before spending credits. The BXT-32 goal card images used `google/gemini-3.1-flash-image` (about 0.07 USD per image). Note the generator in a comment next to the `MauiImage` include.

# Coach voice recordings
- The voice for new and re-recorded coach lines is the one whose `voice-generation/<locale>/<voice>/voice.json` has `recordNewPhrases: true` (now Graham, Fish Audio, also the app's default voice). Each voice has its own folder with that file, which only says who speaks: character, provider (Fish Audio or ElevenLabs), model, voice id, source page, and whether it is the default or incomplete. Read it before recording anything; add a new voice as a new folder with its own `voice.json`.
- Wordings live once per locale in `voice-generation/<locale>/tones/normal.json`, `energetic.json` and `relaxing.json`, shared by all voices. Each tone file holds its description, the instruction sent to the model and, per phrase key, one or more wordings (write the text exactly as it should be said). The request sent is `[instruction] wording` (Fish Audio syntax; another provider may need its own).
- After editing run `python3 scripts/generate-voice-pack.py voice-generation/en-us/graham` (use `--dry-run` first). It records only what is missing or changed, removes what is no longer listed, trims, and writes the pack's `audio-manifest.json`, the only file the app reads (files, measured lengths, SHA-256). It spends OpenRouter credits: ask the owner first. Unit tests check that every complete voice has every recording, that each index matches its files and that the tone files cover what the app can say.
- Workout commands (technique names, called combinations, round commands) are to be spoken fast: a quick, clipped way of talking, never slow speech. Ask for that in the tone instruction and choose short wordings. The current recordings are not fast enough, so the app plays commands at `PureSpeechSpeed.AtNormalPace` (slightly faster still at faster paces); when they are re-recorded fast, set it back to 1 so they are not sped up twice.
- Which tone the app asks for is one table, `PureCoachTone`: rounds are energetic except the listed informative lines and encouragement; lead-in, warm-up, rests and closing normal; cool-down relaxing. Never normalise loudness: quiet lines are meant to be quieter.

# Store listing & privacy policy
- The Boxing Trainer app page lives on cardiocanwait.com (`https://www.cardiocanwait.com/boxingtrainer/`; privacy policy: `https://www.cardiocanwait.com/boxingtrainer/privacy.html`), and that page hosts the privacy policy.
- Use that page URL as the app website, and the same page as the privacy policy URL, in store consoles (Google Play Console etc.).
- The store developer account is Cardio Can Wait (not the personal Google account of Bartosz Jarmuz); always drive the browser session signed in as Cardio Can Wait.
