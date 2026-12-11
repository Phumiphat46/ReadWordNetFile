# Thai Taxonomy (`is-a`) Query Patterns Guide

This guide explains how the **Sentence Analyzer** understands Thai **"is-a"** (category/subset) questions and statements, how it extracts `{x}` (Subject) and `{y}` (Category), and what kinds of sentences users can enter.

## 1. How It Works (Quick Overview)

When you enter a sentence, the analyzer checks it against a list of patterns **from top to bottom**:

1. **Splits the sentence** around a Thai linking verb (`เป็น`, `คือ`, `จัดเป็น`, `ถือเป็น`, `นับเป็น`, or `ใช่`) to extract:
   * **`{x}`** = The specific item or concept (e.g., `สุนัข`)
   * **`{y}`** = The broader category or class (e.g., `สัตว์เลี้ยงลูกด้วยนม`)
2. **Ignores polite endings & question marks** automatically (`ครับ`, `ค่ะ`, `คะ`, `นะ`, `นะครับ`, `นะคะ`, `?`, `？`).
3. **Matches the tone of your question** so the reply sounds natural (e.g., replying *"เป็นความจริงครับ..."* if you asked *"จริงหรือเปล่าที่..."*).

> **Important Rule:** More specific patterns (like hearsay checks, category classifiers, and questions) are checked **first**, while plain statements (`{x} เป็น {y}`) are at the bottom as a fallback.

## 2. Supported Query Patterns

Here are all **11 supported patterns** in priority order, using **`{x}` = สุนัข** and **`{y}` = สัตว์เลี้ยงลูกด้วยนม**:

### 1. Hearsay & Fact-Checking (`ThaiHearsayTruth`)

Used when verifying rumors, claims, or facts starting with *"จริงหรือเปล่าที่..."* or *"จริงไหมที่..."*.

* **Template:** `จริงหรือเปล่าที่เขาว่า / จริงไหมที่ {x} เป็น {y} ?`
* **Supported Variations:**
  * **Prefixes:** `จริงหรือเปล่าที่`, `จริงหรือเปล่าที่เขาว่า`, `จริงหรือป่าวที่`, `จริงรึเปล่าที่`, `จริงรึป่าวที่`, `จริงอะป่าวที่`, `จริงอ่ะป่าวที่`, `จริงไหมที่`, `จริงมั้ยที่`
  * **Verbs:** `เป็น`, `คือ`, `จัดเป็น`, `ถือเป็น`, `นับเป็น`
* **Examples:**
  * `จริงหรือเปล่าที่เขาว่าสุนัขเป็นสัตว์เลี้ยงลูกด้วยนม?`
  * `จริงไหมที่สุนัขเป็นสัตว์เลี้ยงลูกด้วยนม?`
* **Responses:**
  * **True:** `เป็นความจริงครับ {x} เป็น {y}`
  * **False:** `ไม่จริงครับ ความจริงแล้ว {x} ไม่ได้เป็น {y}`

### 2. Taxonomic Category & Classifiers (`ThaiTaxonomicClassifier`)

Used when explicitly asking if `{x}` is a *kind*, *type*, or *class* of `{y}`.

* **Template:** `{x} เป็นชนิดหนึ่งของ / ประเภทของ / จำพวก {y}`
* **Supported Keywords:** Must include `ชนิด`, `ประเภท`, or `จำพวก` (optionally followed by `หนึ่ง` and/or `ของ`).
* **Examples:**
  * `สุนัขเป็นชนิดหนึ่งของสัตว์เลี้ยงลูกด้วยนม`
  * `สุนัขเป็นประเภทของสัตว์เลี้ยงลูกด้วยนมไหม?`
  * `สุนัขจัดเป็นจำพวกสัตว์เลี้ยงลูกด้วยนมหรือเปล่า?`
* **Responses:**
  * **True:** `ใช่ครับ {x} จัดอยู่ในประเภท {y}`
  * **False:** `ไม่ใช่ครับ {x} ไม่ได้จัดอยู่ในประเภท {y}`

### 3. Standard "Or Not" Questions (`ThaiIsOrNot`)

Used for general yes/no questions ending in `หรือเปล่า` or its casual spoken spellings.

* **Template:** `{x} เป็น {y} หรือเปล่า? / รึเปล่า? / อะป่าว?`
* **Supported Endings:** `ใช่หรือเปล่า`, `ใช่รึเปล่า`, `ใช่หรือป่าว`, `หรือเปล่า`, `รึเปล่า`, `หรือป่าว`, `อะป่าว`, `อ่ะป่าว`
* **Examples:**
  * `สุนัขเป็นสัตว์หรือเปล่า?`
  * `สุนัขเป็นสัตว์เลี้ยงลูกด้วยนมรึเปล่า?`
  * `สุนัขเป็นสัตว์เลี้ยงลูกด้วยนมอะป่าว?`
* **Responses:**
  * **True:** `ใช่ครับ {x} เป็น {y} :)`
  * **False:** `ไม่ใช่ครับ {x} ไม่ได้เป็น {y}`

### 4. Standard "Mai" Yes/No Questions (`ThaiStandardYesNo`)

Used for standard questions ending in `ไหม`, `ใช่ไหม`, or `มั้ย`.

* **Template:** `{x} เป็น {y} ไหม? / ใช่ไหม? / มั้ย?`
* **Supported Endings:** `ใช่ไหม`, `ไหม`, `มั้ย`
* **Examples:**
  * `สุนัขเป็นสัตว์เลี้ยงลูกด้วยนมไหม?`
  * `สุนัขเป็นสัตว์เลี้ยงลูกด้วยนมใช่ไหม?`
  * `สุนัขเป็นสัตว์เลี้ยงลูกด้วยนมมั้ย?`
* **Responses:**
  * **True:** `ใช่ครับ {x} เป็น {y}`
  * **False:** `ไม่ใช่ครับ {x} ไม่ได้เป็น {y}`

### 5. Casual / Surprised Questions with "เป็น" (`ThaiCasualSurprise`)

Used for conversational or surprised inquiries using `เป็น` (or `คือ`, `จัดเป็น`, `ถือเป็น`, `นับเป็น`) and ending in `หรอ`, `เหรอ`, `จริงหรอ`, or `จริงเหรอ`.

* **Template:** `{x} เป็น {y} หรอ? / เหรอ?`
* **Supported Endings:** `จริงหรอ`, `จริงเหรอ`, `หรอ`, `เหรอ`
* **Examples:**
  * `สุนัขเป็นสัตว์เลี้ยงลูกด้วยนมหรอ?`
  * `สุนัขเป็นสัตว์เลี้ยงลูกด้วยนมเหรอ?`
* **Responses:**
  * **True:** `ใช่แล้วครับ {x} เป็น {y} จริงๆ :)`
  * **False:** `เปล่าครับ {x} ไม่ได้เป็น {y}`

### 6. Casual / Surprised Questions with "ใช่" (`ThaiChaiSurprise`)

Used for surprised double-checks placing `ใช่` directly between `{x}` and `{y}` and ending in `หรอ`, `เหรอ`, `จริงหรอ`, or `จริงเหรอ`.

* **Template:** `{x} ใช่ {y} หรอ? / เหรอ?`
* **Supported Endings:** `จริงหรอ`, `จริงเหรอ`, `หรอ`, `เหรอ`
* **Examples:**
  * `สุนัขใช่สัตว์เลี้ยงลูกด้วยนมหรอ?`
  * `สุนัขใช่สัตว์เลี้ยงลูกด้วยนมเหรอ?`
* **Responses:**
  * **True:** `ใช่แล้วครับ {x} คือ {y} จริงๆ`
  * **False:** `เปล่าครับ {x} ไม่ใช่ {y}`

### 7. Direct Confirmation with "ใช่...หรือเปล่า" (`ThaiClassifyOrNot`)

Used when placing `ใช่` directly between `{x}` and `{y}` instead of `เป็น`, ending with `หรือเปล่า` variants.

* **Template:** `{x} ใช่ {y} หรือเปล่า?`
* **Supported Endings:** `หรือเปล่า`, `รึเปล่า`, `หรือป่าว`, `อะป่าว`, `อ่ะป่าว`
* **Examples:**
  * `สุนัขใช่สัตว์เลี้ยงลูกด้วยนมหรือเปล่า?`
  * `สุนัขใช่สัตว์เลี้ยงลูกด้วยนมรึเปล่า?`
* **Responses:**
  * **True:** `ใช่ครับ {x} จัดเป็น {y}`
  * **False:** `ไม่ใช่ครับ {x} ไม่ได้จัดเป็น {y}`

### 8. Direct Confirmation with "ใช่...ไหม" (`ThaiConfirmMai`)

Used when placing `ใช่` between `{x}` and `{y}`, ending with `ไหม`, `ใช่ไหม`, or `มั้ย`.

* **Template:** `{x} ใช่ {y} ไหม?`
* **Supported Endings:** `ใช่ไหม`, `ไหม`, `มั้ย`
* **Examples:**
  * `สุนัขใช่สัตว์เลี้ยงลูกด้วยนมไหม?`
  * `สุนัขใช่สัตว์เลี้ยงลูกด้วยนมมั้ย?`
* **Responses:**
  * **True:** `ใช่ครับ {x} คือ {y}`
  * **False:** `ไม่ใช่ครับ {x} ไม่ใช่ {y}`

### 9. Classification Statements (`ThaiClassifyStatement`)

Used for declarative sentences that classify `{x}` into `{y}` without a question ending.

* **Template:** `{x} จัดเป็น / ถือเป็น / นับเป็น {y}`
* **Examples:**
  * `สุนัขจัดเป็นสัตว์เลี้ยงลูกด้วยนม`
  * `สุนัขถือเป็นสัตว์เลี้ยงลูกด้วยนม`
  * `สุนัขนับเป็นสัตว์เลี้ยงลูกด้วยนม`
* **Responses:**
  * **True:** `ถูกต้องครับ {x} จัดเป็น {y}`
  * **False:** `ไม่ถูกต้องครับ {x} ไม่ได้จัดเป็น {y}`

### 10. Definition Statements with "คือ" (`ThaiDefinitionKue`)

Used for declarative statements defining `{x}` as `{y}` using `คือ`.

* **Template:** `{x} คือ {y}`
* **Examples:**
  * `สุนัขคือสัตว์เลี้ยงลูกด้วยนม`
* **Responses:**
  * **True:** `ถูกต้องครับ {x} คือ {y}`
  * **False:** `ไม่ถูกต้องครับ {x} ไม่ใช่ {y}`

### 11. Basic Statements with "เป็น" (`ThaiBasicPen`)

The base fallback rule for simple declarative statements using `เป็น`.

* **Template:** `{x} เป็น {y}`
* **Examples:**
  * `สุนัขเป็นสัตว์`
  * `สุนัขเป็นสัตว์เลี้ยงลูกด้วยนม`
* **Responses:**
  * **True:** `ถูกต้องครับ {x} เป็น {y}`
  * **False:** `ไม่ถูกต้องครับ {x} ไม่ได้เป็น {y}`

## 3. Quick Tips for Users

* **Spaces are optional:** Both `สุนัขเป็นสัตว์ไหม?` and `สุนัข เป็น สัตว์ ไหม ?` work identically.
* **Polite particles are supported everywhere:** You can add `ครับ`, `ค่ะ`, `คะ`, `นะ`, `นะครับ`, or `นะคะ` to the end of any sentence.
* **What is NOT supported:**
  * **Negative sentences** containing `ไม่ใช่` or `ไม่ได้เป็น` (e.g., *"สุนัขไม่ใช่แมวใช่ไหม?"*).
  * **Open-ended "What" questions** (e.g., *"สุนัขคืออะไร?"* or *"สัตว์เลี้ยงลูกด้วยนมมีอะไรบ้าง?"*).
  * **Other relationships** such as Part-Of (`มีส่วนประกอบ`, `เป็นส่วนหนึ่งของ`).