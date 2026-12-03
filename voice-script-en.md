# BoxingTrainer: English voice script (voice pack input)

Source of truth: `PureAudioVocabulary` (Primitives), `AudioInstructionCue` / `AudioTransitionCue` / `AudioFeedbackCue` (Domain/Audio),
`DefaultTechniqueVocabulary` (Domain/Techniques), `PureVoicePackLayout` (Primitives), as of master `efb1f4c`.
Total: **134 recordings** = 77 technique + 6 instruction + 34 transition (7 cues and 27 coach line wordings) + 6 feedback + 11 duration.
Technique phrases and the spoken wording of durations are proposals; the instruction, transition and feedback phrases are fixed by the code comments.

## Voices and tones (BXT-45)
`voice-generation/en-us/phrases.json` is the list the recordings are generated from, with the tones of every phrase; `voice-generation/en-us/<voice>/voice.json` describes each voice and the direction of each tone; `scripts/generate-voice-pack.py` records and packages them. Toned recordings are stored as `voices/{assetFolder}/{tone}/{category}/{name}.mp3`. The rules below describe the first, single-tone pack and the wording of the phrases.

## Output rules for the generating agent

- Generic batch input: `voice-requests/boxingtrainer-en.jsonl`. Each JSONL row has an `id`, exact `text`, and relative `output` path; the CLI does not parse this Markdown table or contain BoxingTrainer-specific rules.
- Language/locale: English, `en-US`. Suggested voice id: `en-us-coach` (1 to 64 chars of letters, digits, `-`, `_`, `.`; must not start with a dot).
- One file per row below. The JSONL `output` path is relative to the selected output directory and follows `voices/{voiceId}/{category}/{name}.mp3`, with category lowercase (`technique`, `instruction`, `duration`, `transition`, `feedback`).
  Example: `voices/en-us-coach/technique/left-hook.mp3`.
- Key = `category.name` (for example `technique.left-hook`). Names are lowercase kebab-case and must not be changed.
- Voice: a single consistent coach voice, clear, firm, energetic, loud enough to be heard over music and gym noise. Same voice, pace and loudness for every file.
- Each file is ONE short phrase, spoken exactly as written in the "Spoken text" column, with no extra words and no sentence-final trailing breath or noise.
- Trim phrase-edge silence after generation to about 50 ms or less at the start and about 100 ms or less at the end, with no sentence-final trailing breath or noise. Do not generate pause files or add silence buffers to phrase assets; the application controls pauses and fragment timing during playback. The scheduler concatenates fragments (for example `technique.jab` + `technique.cross` + `technique.left-hook`), so techniques must sound natural when chained, with neutral intonation and no falling "end of sentence" tone. Techniques are commands, spoken as short punchy calls.
- Durations are whole phrases and are never built from digit fragments.
- Techniques are also used in drill announcements, for example "Burpees" followed by "Thirty seconds!", so conditioning names are spoken in a form that works as both a command and an announcement.
- Keep the CLI generation manifest alongside the audio. It records each phrase key, exact text, output path, model, voice, locale, response format, byte size and OpenRouter generation id, but not duration or edge silence. Also produce the application timing manifest with each trimmed file's duration, measured leading and trailing silence, voice id and locale. It has no file paths or URLs. The application schedules pauses between phrase files.
- Do not add recordings that are not listed. Do not rename keys.

The 2 warm-up movements and 13 cool-down exercises added in BXT-47 are recorded with Graham only; the Peter Griff pack is closed and does not hold them. Their calm takes and generation manifest are in `voice-generation/en-us/graham`, in the layout of BXT-45's recording tool, which trims and packages them once the phrases are listed in its `phrases.json` (tone `calm`).

## 1. Techniques (77): `voices/{voiceId}/technique/{name}`

Sided techniques are recorded as "left" and "right". The app picks the side from the technique's lead or rear limb and the user's stance (orthodox: lead is left; southpaw: lead is right), so one set of clips serves both stances.

### Punches (10)
| Key | Spoken text |
|---|---|
| technique.jab | Jab |
| technique.cross | Cross |
| technique.left-hook | Left hook |
| technique.right-hook | Right hook |
| technique.left-uppercut | Left uppercut |
| technique.right-uppercut | Right uppercut |
| technique.body-jab | Body jab |
| technique.body-cross | Body cross |
| technique.left-body-hook | Left body hook |
| technique.right-body-hook | Right body hook |

### Kicks (9)
| Key | Spoken text |
|---|---|
| technique.left-teep | Left front kick |
| technique.right-teep | Right front kick |
| technique.left-low-kick | Left low kick |
| technique.right-low-kick | Right low kick |
| technique.left-middle-kick | Left middle kick |
| technique.right-middle-kick | Right middle kick |
| technique.left-high-kick | Left high kick |
| technique.right-high-kick | Right high kick |
| technique.switch-kick | Switch kick |

### Knees and elbows (5)
| Key | Spoken text |
|---|---|
| technique.left-knee | Left knee |
| technique.right-knee | Right knee |
| technique.left-elbow | Left elbow |
| technique.right-elbow | Right elbow |
| technique.downward-elbow | Downward elbow |

### Spoken variants (15): bare side-less calls and punch numbers
Used by the cue style and side rules (BXT-27). A bare clip is spoken when the technique is on the side opposite to the previous strike; the explicit left/right clips above are spoken when it is on the same side or opens the combination. The teep is spoken as "front kick" (its key stays `teep`). Number clips are used when the user chooses numeric cues (1 jab, 2 cross, 3 lead hook, 4 rear hook, 5 lead uppercut, 6 rear uppercut, in stance terms).
| Key | Spoken text |
|---|---|
| technique.hook | Hook |
| technique.uppercut | Uppercut |
| technique.body-hook | Body hook |
| technique.teep | Front kick |
| technique.low-kick | Low kick |
| technique.middle-kick | Middle kick |
| technique.high-kick | High kick |
| technique.knee | Knee |
| technique.elbow | Elbow |
| technique.number-1 | One |
| technique.number-2 | Two |
| technique.number-3 | Three |
| technique.number-4 | Four |
| technique.number-5 | Five |
| technique.number-6 | Six |

### Defences (8)
| Key | Spoken text |
|---|---|
| technique.slip | Slip |
| technique.duck | Duck |
| technique.roll | Roll |
| technique.lean-back | Lean back |
| technique.parry | Parry |
| technique.block-high | Block high |
| technique.block-body | Block body |
| technique.check-kick | Check the kick |

### Footwork (5)
| Key | Spoken text |
|---|---|
| technique.step-back | Step back |
| technique.step-forward | Step forward |
| technique.pivot | Pivot |
| technique.sidestep | Sidestep |
| technique.switch-stance | Switch stance |

### Conditioning (5)
| Key | Spoken text |
|---|---|
| technique.sprawl | Sprawls |
| technique.pushup | Push-ups |
| technique.squat-jump | Squat jumps |
| technique.mountain-climber | Mountain climbers |
| technique.burpee | Burpees |

### Warm-up movements (7)
| Key | Spoken text |
|---|---|
| technique.light-bounce | Light bounce |
| technique.arm-circles | Arm circles |
| technique.jumping-jacks | Jumping jacks |
| technique.torso-twists | Torso twists |
| technique.hip-circles | Hip circles |
| technique.bodyweight-squats | Bodyweight squats |
| technique.high-knees | High knees |

### Cool-down exercises (13)
| Key | Spoken text |
|---|---|
| technique.neck-rolls | Neck rolls |
| technique.shoulder-rolls | Shoulder rolls |
| technique.chest-stretch | Chest stretch |
| technique.upper-back-stretch | Upper back stretch |
| technique.standing-forward-fold | Forward fold |
| technique.wide-leg-fold | Wide-leg fold |
| technique.plank | Plank |
| technique.cat-cow | Cat-cow stretch |
| technique.cobra-stretch | Cobra stretch |
| technique.childs-pose | Child's pose |
| technique.butterfly-stretch | Butterfly stretch |
| technique.knees-to-chest | Knees to chest |
| technique.deep-breathing | Deep breathing |

## 2. Instructions (6): `voices/{voiceId}/instruction/{name}`
| Key | Spoken text |
|---|---|
| instruction.keep-guard-up | Hands up! |
| instruction.reset-stance | Reset your stance |
| instruction.switch-stance | Switch stance |
| instruction.combine | Combine |
| instruction.breathe | Breathe |
| instruction.move-around | Keep moving |

Note: `instruction.switch-stance` and `technique.switch-stance` are two separate recordings with the same wording; the instruction is a coaching cue, the technique is a drilled movement. Record both, and they may be identical.

## 3. Transitions (7): `voices/{voiceId}/transition/{name}`
| Key | Spoken text |
|---|---|
| transition.get-ready | Get ready |
| transition.round-start | Fight! |
| transition.round-end | Time! Stop |
| transition.rest-start | Rest |
| transition.ten-seconds-left | Ten seconds left |
| transition.last-round | Last round |
| transition.workout-complete | Workout complete |

## 4. Feedback (6): `voices/{voiceId}/feedback/{name}`
| Key | Spoken text | Context |
|---|---|---|
| feedback.good | Good! | encouragement |
| feedback.keep-going | Keep going! | encouragement |
| feedback.stay-sharp | Stay sharp! | correction |
| feedback.well-done | Well done! | encouragement |
| feedback.slowing-down | Okay, slowing down! | spoken right after the user pressed Slower |
| feedback.speeding-up | Speeding up! | spoken right after the user pressed Faster |

## 5. Durations (11): `voices/{voiceId}/duration/{name}`
Whole phrases, used in drill announcements after the technique name(s).
| Key | Spoken text |
|---|---|
| duration.5-seconds | Five seconds! |
| duration.10-seconds | Ten seconds! |
| duration.15-seconds | Fifteen seconds! |
| duration.20-seconds | Twenty seconds! |
| duration.30-seconds | Thirty seconds! |
| duration.45-seconds | Forty-five seconds! |
| duration.1-minute | One minute! |
| duration.90-seconds | Ninety seconds! |
| duration.2-minutes | Two minutes! |
| duration.3-minutes | Three minutes! |
| duration.5-minutes | Five minutes! |

## 6. Coach line wordings (27): `voices/{voiceId}/transition/{name}`
Extra wordings of repeated coach lines (`PureCoachLines`, BXT-26). The first wording of a line that already had a recording keeps its original key
(for example `transition.ten-seconds-left`, `duration.30-seconds`); the numbered keys are alternatives the app rotates through.
| Key | Spoken text |
|---|---|
| transition.two-minutes-left | Two minutes left |
| transition.two-minutes-left-2 | Only two minutes remaining |
| transition.two-minutes-left-3 | Last two minutes |
| transition.one-minute-left | One minute left |
| transition.one-minute-left-2 | Last minute |
| transition.one-minute-left-3 | Sixty seconds to go |
| transition.thirty-seconds-left-2 | Half a minute to go |
| transition.thirty-seconds-left-3 | Thirty seconds left |
| transition.thirty-seconds-start-2 | Half a minute |
| transition.thirty-seconds-start-3 | Thirty seconds, go |
| transition.twenty-seconds-left-2 | Only twenty seconds |
| transition.twenty-seconds-left-3 | Twenty to go |
| transition.ten-seconds-left-2 | Last ten seconds |
| transition.ten-seconds-left-3 | Ten more seconds |
| transition.finisher | Finisher! |
| transition.finisher-2 | Time to finish strong |
| transition.finisher-3 | Last push |
| transition.rest-start-2 | Take a breather |
| transition.rest-start-3 | Recover now |
| transition.next-round | Hands up for the next one |
| transition.next-round-2 | Get ready for the next round |
| transition.next-round-3 | Next round coming up |
| transition.last-round-coming | Last one coming up |
| transition.last-round-coming-2 | One more round to go |
| transition.last-round-coming-3 | Final round is next |
| transition.last-round-2 | Final round |
| transition.last-round-3 | This is the last one |

## Checklist for the agent
1. From the BoxingTrainer checkout root, follow the OpenRouter TTS skill's BoxingTrainer batch example to produce all 134 files with exactly the paths above; select a model and voice it supports, plus the desired delivery instructions.
2. Retain the CLI generation manifest (model, voice, locale, format, generation id, exact phrase, output path and byte size) under the voice-pack output tree, separate from audio files. Separately trim phrase-edge silence and produce the application timing manifest (duration, leading silence and trailing silence after trimming, voice id and locale). App playback owns pause timing; the generator does not add pause assets or silence buffers.
3. Verify there are no missing or extra keys: 77 technique, 6 instruction, 34 transition, 6 feedback, 11 duration.
4. Listen-check or measure that no file clips the first or last word.
