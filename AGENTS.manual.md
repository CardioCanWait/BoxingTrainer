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
