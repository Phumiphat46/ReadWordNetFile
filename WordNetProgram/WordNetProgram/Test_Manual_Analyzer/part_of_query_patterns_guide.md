# Part-Of (`part-of`) Query Patterns Guide

This guide explains how the **Part-Of Analyzer** (`PartOf_Analyzer_131226`) understands Thai and English
**"X is a part of Y"** questions and statements, and how it decides whether they are true.

## 1. How it works

1. **Find X and Y in the sentence.** The sentence is checked against the patterns in `part_of_query_patterns.json`
   from top to bottom (questions first, plain statements last), and split around a part-of connector:
   * `{x}` = the part (e.g. `ปารีส`)
   * `{y}` = the whole (e.g. `ยุโรป`)
2. **Fix small mistakes first.**
   * Polite endings and question marks are ignored (`ครับ`, `ค่ะ`, `คะ`, `นะ`, `?`).
   * Common chat spellings are normalised: `ส่วนนึง` → `ส่วนหนึ่ง`, `เปนส่วน` → `เป็นส่วน`, `อยูใน` → `อยู่ใน`, `มั๊ย` → `มั้ย`.
   * A connector with one wrong, missing or extra letter is repaired (e.g. `เป็นส่วนหนึ่งขอ` → `เป็นส่วนหนึ่งของ`).
3. **Find the words in WordNet.** Thai names can be typed without their prefix: `ปารีส` finds `กรุงปารีส`,
   `ยุโรป` finds `ทวีปยุโรป`, `ฝรั่งเศส` finds `ประเทศฝรั่งเศส`. Small typos are also matched (`pariss` → `Paris`).
4. **Prove it.** X is a part of Y when Y can be reached from X by following **HolonymsPart** (the wholes) upward.
   Part-of is transitive: Paris → France → Europe, so Paris is a part of Europe.

## 2. Possible answers

| Result | Meaning | Example |
|---|---|---|
| ✔ PROVED | Y is a whole of X (directly or through other wholes) | ปารีสเป็นส่วนหนึ่งของยุโรปไหม? |
| ✖ Reversed | It is the other way round: Y is a part of X | ยุโรปเป็นส่วนหนึ่งของปารีสหรอ? |
| ✖ Separate parts | X and Y are both parts of the same whole, but not of each other | แอฟริกาเป็นส่วนหนึ่งของออสเตรเลียหรือเปล่า? (both are parts of the eastern hemisphere) |
| ✖ Not connected | No part-whole link between X and Y | |
| Step 1 / 2 failed | X or Y is not in the data | |

The evidence trail shows each step (Node X, Node Y, the chain of wholes, or the common whole).

## 3. Supported patterns (in priority order)

Connectors used in the Thai patterns: `เป็นส่วนหนึ่งของ`, `เป็นส่วนประกอบของ`, `เป็นองค์ประกอบของ`, `เป็นชิ้นส่วนของ`,
`เป็นส่วนของ`, `ถือเป็นส่วนหนึ่งของ`, `นับเป็นส่วนหนึ่งของ`, `จัดเป็นส่วนหนึ่งของ`, `ส่วนหนึ่งของ`, `ตั้งอยู่ใน`, `อยู่ใน`.

| # | Id | Template | Example |
|---|---|---|---|
| 1 | `ThaiHearsayTruth` | จริงหรือเปล่าที่เขาว่า / จริงไหมที่ {x} เป็นส่วนหนึ่งของ {y} | จริงไหมที่กรุงปารีสอยู่ในทวีปยุโรป? |
| 2 | `ThaiReverseHasPart` | {y} มี {x} เป็นส่วนหนึ่ง / เป็นส่วนประกอบ (ไหม) | ทวีปยุโรปมีประเทศฝรั่งเศสเป็นส่วนหนึ่งไหม? |
| 3 | `ThaiConsistsOf` | {y} ประกอบด้วย {x} (ไหม) | ซีกโลกตะวันออกประกอบด้วยแอฟริกาและออสเตรเลียไหม? |
| 4 | `ThaiIsOrNot` | {x} เป็นส่วนหนึ่งของ {y} หรือเปล่า / รึเปล่า / อะป่าว | กรุงปารีสอยู่ในทวีปยุโรปรึเปล่า |
| 5 | `ThaiStandardYesNo` | {x} เป็นส่วนหนึ่งของ {y} ไหม / ใช่ไหม / มั้ย | ปารีสเป็นส่วนหนึ่งของฝรั่งเศสไหม? |
| 6 | `ThaiCasualSurprise` | {x} เป็นส่วนหนึ่งของ {y} หรอ / เหรอ | ยุโรปเป็นส่วนหนึ่งของปารีสหรอ? |
| 7 | `ThaiStatement` | {x} เป็นส่วนหนึ่งของ {y} | แอฟริกาเป็นส่วนของซีกโลกตะวันออก |
| 8 | `EnglishQuestion` | Is/Are {x} (a) part of {y}? | Are Africa and Australia part of the eastern hemisphere? |
| 9 | `EnglishInQuestion` | Is {x} (located) in {y}? | Is Paris in France? |
| 10 | `EnglishReverse` | Does {y} contain / include / have {x} (as a part)? | Does Europe contain France? |
| 11 | `EnglishDefault` | {x} is (a) part of {y} | Paris is part of Europe |

`ThaiStatement` and `EnglishDefault` are also used for the answer wording when X and Y are typed into the boxes directly.

X and Y can be lists: `ปารีสและลียงเป็นส่วนหนึ่งของฝรั่งเศสไหม` (และ / กับ / and = all must be true; หรือ / or = one is enough).

## 4. Adding a pattern

Add an object to `patterns` in `part_of_query_patterns.json`. The regex must have the named groups `(?<x>...)` and `(?<y>...)`
(they can appear in either order, as in the reversed patterns) and normally ends with `{POLITE_TAIL}`.
Put more specific patterns above the general ones. The analyzer reloads the file automatically when it changes.
