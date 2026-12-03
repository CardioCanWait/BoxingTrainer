# BoxingTrainer: English voice script (voice pack input)

Source of truth: `PureAudioVocabulary` (Primitives), `AudioInstructionCue` / `AudioTransitionCue` / `AudioFeedbackCue` (Domain/Audio),
`DefaultTechniqueVocabulary` (Domain/Techniques), `PureVoicePackLayout` (Primitives), as of master `efb1f4c`.
Total: **134 recordings** = 77 technique + 6 instruction + 34 transition (7 cues and 27 coach line wordings) + 6 feedback + 11 duration.
Technique phrases and the spoken wording of durations are proposals; the instruction, transition and feedback phrases are fixed by the code comments.

## Recording (BXT-45)
This file documents the wording and meaning of the phrases. To record, follow the "Coach voice recordings" note in `AGENTS.md`: `voice-generation/en-us/phrases.json` lists the phrases and tones, `voice-generation/en-us/<voice>/voice.json` describes each voice and its directions, and `scripts/generate-voice-pack.py` generates, trims and packages them as `voices/{assetFolder}/{tone}/{category}/{name}.mp3`. A new or changed phrase goes into both this file and `phrases.json`. Keys are lowercase kebab-case and are not renamed.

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
