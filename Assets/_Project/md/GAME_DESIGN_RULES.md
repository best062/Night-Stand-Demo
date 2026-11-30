# GAME_DESIGN_RULES.md — Night Stand (Demo)

## 1. Project Overview & Tech Stack
- **Game Title:** Night Stand (Demo)
- **Genre:** First-Person Anomaly Detection / Simulation (Balanced: Detective Investigation + Light Horror/Jumpscare)
- **Target Playtime (Demo):** 9 Minutes per main shift (540 real seconds for 18:00 – 06:00, excluding pre-shift 17:30 – 18:00 waiting period).
- **Engine & Pipeline:** Unity `6000.6.6f1` (Unity 6) / Universal Render Pipeline (URP) / C#.
- **Current Project State:** Complete Phase 1–4 Core Architecture, GI262 Data Structures Implementation, In-Game Admin Control Panel (`F1`), and Automated Greybox Scene Generator (`NightStand > Generate Greybox Test Scene`).
- **Core Premise:** ผู้เล่นรับบทเป็น รปภ. กะดึกประจำป้อมหน้าหมู่บ้าน มีหน้าที่ตรวจสอบรถยนต์และบุคคล (NPC) ที่ขอผ่านเข้าหมู่บ้าน โดยมี **เพื่อนร่วมงาน AI (AI Partner)** คอยติดต่อสื่อสาร มอบหมายภารกิจ (Quest) และส่งอุปกรณ์ (Equipment) ให้จากอีกฝั่งหนึ่ง

---

## 2. Scoring & Feature Architecture (Total 23 Points)
โค้ดและระบบทั้งหมดต้องครอบคลุมและแยกโครงสร้างชัดเจนตามเกณฑ์ 4 หมวดหลัก (23 คะแนน) ดังนี้:

1. **Scene (7 Points)**
   - `Waypoint / Navigate` (3p): ระบบจุดนำสายตา (3D World Marker / UI Indicator) รอบตัวรถ
     - **Dynamic Behavior:** ในช่วงแรก (คันแรกๆ / Wave 1) จะแสดงกรอบนำทางครบทุกจุดพื้นฐาน (ป้ายทะเบียน, คนขับ, เอกสาร) แต่เมื่อเข้า Wave ถัดไป กรอบพื้นฐานจะหายไป (ผู้เล่นต้องจำเอง) และจะแสดงเฉพาะ **จุดตรวจใหม่ที่ปลดล็อกตามช่วงเวลา** เท่านั้น (เช่น เบาะหลัง, ท้ายรถ)
   - `Object Spawn` (2p): ระบบสุ่มและสร้างคิวรถยนต์ (`Vehicle`) ที่ขับเข้ามาจอดรอหน้าไม้กั้นตามช่วงเวลา
   - `Item Spawn` (2p): จุดเกิดของเอกสารหลักฐานบนโต๊ะป้อมยาม (เช่น ใบรายชื่อลูกบ้าน, เอกสารทะเบียน) และอุปกรณ์ที่เพื่อน AI ส่งมาให้
2. **Character (10 Points)**
   - `Equipment` (2p): ระบบ Inventory ถือของมือขวาได้ **ทีละ 1 ชิ้น** สลับใช้งานผ่านปุ่มเลข `1-2-3` (หรือ Scroll Wheel / ช่อง Inventory) เช่น `Flashlight` (ไฟฉาย), `Key` (กุญแจ), `Eliminator` (อุปกรณ์ปราบ Anomaly)
   - `Dialogue with NPC` (3p): ระบบบทสนทนาโต้ตอบกับคนขับ/ผู้โดยสารในรถเพื่อซักถามข้อมูลและจับพิรุธ
   - `Quest` (5p): ระบบภารกิจที่สั่งการโดย **เพื่อน AI (AI Partner)** (ผ่านวิทยุ/หน้าจอติดต่อ) แบ่งเป็น Main Quest (อยู่ให้ครบกะ 06:00 น.) และ Side Quest ระหว่างคืน (เช่น ตรวจรถต้องสงสัย, ใช้กุญแจไขหาแฟ้มข้อมูลในป้อม, ปลดล็อกอุปกรณ์ใหม่)
3. **Enemy (5 Points)**
   - `Wave` (2p): แบ่งช่วงเวลา 1 กะหลัก (9 นาทีจริง = 540 วินาที, Wave ละ 3 นาที) ออกเป็น 3 Waves ตามเวลาในเกม:
     - **Wave 1 (18:00 – 22:00):** ระดับง่าย เน้นจับผิดเอกสารและสภาพภายนอกรถ (`Valid 70% / Anomaly 20% / Invalid 10%`)
     - **Wave 2 (22:00 – 02:00):** ระดับปานกลาง ต้องใช้ไฟฉายส่องจุดอับ ถามจี้จุดใน Dialogue และเริ่มมีจังหวะ Jumpscare เบาๆ (`Valid 50% / Anomaly 36% / Invalid 14%`)
     - **Wave 3 (02:00 – 06:00):** ระดับยาก ความมืดจัด บรรยากาศกดดัน Anomaly มีความซับซ้อนสูง (`Valid 32% / Anomaly 52% / Invalid 16%`)
   - `Type` (3p): จำแนกประเภท Entity ที่เข้าป้อมเป็น 3 กลุ่มหลัก:
     1. `Normal (Valid)`: คนปกติ เอกสารถูกต้อง -> **ต้องเปิดไม้กั้นให้ผ่าน (Allow)**
     2. `Normal (Invalid / Rare Case)`: คนปกติ แต่เอกสารมีปัญหา (เช่น บัตรหมดอายุ, ลืมต่อทะเบียน) **โอกาสออกน้อยมากและตรวจจับได้ค่อนข้างยาก** -> **ต้องกดปฏิเสธ/ไล่กลับ (Deny)** *(ห้ามใช้อุปกรณ์ปราบเด็ดขาด)*
     3. `Anomaly`: สิ่งผิดปกติ/ตัวปลอม -> **ต้องใช้อุปกรณ์ปราบกำจัด (Eliminate)** แบ่งย่อยได้เป็น:
        - `NPC_Anomaly`: ตัวคนขับ/ผู้โดยสารผิดปกติ (เช่น Doppelgänger, Mimic, Cult)
        - `Vehicle_Anomaly`: **ตัวรถเองเป็น Anomaly** แม้คนขับจะดูหรือพูดจาปกติ (เช่น รถสี/รุ่นไม่ตรงทะเบียน, คราบเลือดที่กันชน/ท้ายรถ, ไฟหน้าสีแดง, รอยเล็บสัตว์ประหลาด)
        - `Hybrid_Anomaly`: ผิดปกติทั้งตัวรถและคนขับ
     - *(Resident Entry Rule)* ลูกบ้าน `Normal Valid` แต่ละคนใน `ResidentList` สามารถผ่านเข้าหมู่บ้านได้เพียง **คนละ 1 ครั้งต่อกะ** (หากมีรถทะเบียนซ้ำขับเข้ามาอีกจะถือเป็น Doppelgänger / Anomaly)
4. **Item (1 Point)**
   - `Type` (1p): แยกประเภทไอเทมและพฤติกรรมการใช้งานชัดเจน (`Document`, `Flashlight`, `Key`, `Eliminator`)

### Class Diagram Requirement
- คลาส `Vehicle` ต้องบรรจุหรืออ้างอิงคลาส `NPC` (คนขับ/ผู้โดยสาร) อยู่ภายในเสมอ เพื่อผูกข้อมูลและสถานะระหว่างตัวรถกับคนในรถเข้าด้วยกัน

---

## 3. Controls, Mechanics & Win/Loss Rules

### Controls & Interaction
- **Pre-Shift & Post-Shift Clock-In/Out (`ShiftTerminalBox`):** เริ่มเกมเวลา **17:30 น.** นาฬิกาเดินไปถึง **18:00 น.** แล้วหยุดรอให้เสียบและเก็บคืนบัตรประชาชนที่ตู้ (รถไม่สามารถเกิดก่อนตอกบัตรได้) และเมื่อถึง **06:00 น.** ต้องมาตอกบัตรออกงานที่ตู้ก่อนสรุปผลฉากจบ
- **Movement:** `WASD` เดินในป้อมยามและเดินออกไปตรวจรอบตัวรถได้ / `Mouse Look` หันมุมมอง
- **Interact (`E` หรือ `Left Click`):** รับ/คืนบัตรผ่านจากคนขับ, กดปุ่มเปิด/ปิดไม้กั้น (ไม้กั้นหมุนยกขึ้นด้านบน `+80°` ใช้เวลา **2.25 วินาที** รอขึ้นสุดก่อนรถผ่าน และรอรถพ้นเต็มคันก่อนเอาลง), คุยกับ NPC, หยิบเอกสารขึ้นมาถือ/ดู, ใช้กุญแจไขตู้, ทิ้ง/กู้คืนเอกสารล่าสุดในถังขยะ (`Stack` ความจุ 1 ชิ้น), กดรหัสตู้เซฟ (`SafeBoxInteractable`: `4829`)
- **Dual Item Inspector (`G` และ `F`):**
  - **กด `G`:** หมุนควงดูของที่ถือในมือขวา (CS2 / Valorant Style)
  - **กด `F`:** ดึงของที่ถือมาไว้กลางจอ หมุนดู **360 องศา** เพื่อหาคำใบ้ลับด้านหลังกระดาษหรือใต้อุปกรณ์ (`Q` วางเอกสารกลับโต๊ะ)
- **Side Quest & Waiting Car Rates:**
  - **Side Quest:** สุ่มเกิดต่อ 1 ชั่วโมงในเกม **2.5% (Wave 1) / 25% (Wave 2) / 100% (Wave 3)** และเกิดได้ **1 อันต่อ Wave เท่านั้น**
  - **รถรอคิวต่อท้าย (สูงสุด 1 คัน):** สุ่มเกิดต่อ 20 นาทีในเกม (ทุก 15 วินาทีจริง) **1.5% (Wave 1) / 10% (Wave 2) / 22% (Wave 3)** และมีเวลาพักระหว่างคัน **8–15.5 วินาที** ใน Wave 1 (ลดหลั่นลงเหลือ `0.85x` ใน Wave 2 และ `0.72x` ใน Wave 3) เมื่อไม่มีรถต่อท้าย
- **Realistic Pass Handover & Return Flow:**
  1. เมื่อรถจอดหน้าไม้กั้น บัตรผ่านจะยังไม่วางอยู่บนโต๊ะ แต่คนขับจะยื่นบัตรออกมาที่หน้าต่างรถ (`DriverPassInteractable`)
  2. ผู้เล่นต้องกด `E` รับบัตรที่หน้าต่างรถ (หรือกด `Take Entry Pass` ในหน้าต่าง Dialogue) บัตรจึงจะไปปรากฏบนโต๊ะป้อมยามเพื่อกด `E` เปิดเทียบกับ `ResidentList`
  3. ก่อนกดปุ่ม `Allow` (เขียว) หรือ `Deny` (แดง) ผู้เล่น **ต้องเดินกลับไปคืนบัตรให้คนขับก่อนเสมอ** (`Return Pass`) มิฉะนั้นปุ่มไม้กั้นจะแจ้งเตือนและไม่ทำงาน
  4. **ข้อยกเว้น (Anomaly):** หากตรวจพบว่าเป็น Anomaly สามารถใช้อุปกรณ์ `Eliminator` ยิงกำจัดได้ทันทีโดยไม่ต้องคืนบัตร (บัตรบนโต๊ะจะถูกทำลายหายไปพร้อมตัวรถในช่วงตัดจอดำ Fade to Black)
- **Equipment Use (`Left Click` ขณะถืออุปกรณ์, สลับช่องด้วย `1-2-3` หรือ `Scroll Wheel`):**
  - `Flashlight` (ช่อง 1): เปิด/ปิดไฟฉายส่องจุดอับในรถ
  - `Key` (ช่อง 2): ไขปลดล็อกตู้ล็อกเกอร์ในป้อมยามหรือท้ายรถ (`ILockable` / `LockedTarget`)
  - `Eliminator` (ช่อง 3 - อุปกรณ์ปราบ Anomaly): เล็ง Crosshair ไปที่ตัวรถแล้วคลิกซ้าย -> เล่น Visual/Sound Effect เล็กน้อย -> **ตัดเข้าฉากดำ (Fade to Black) พร้อมเสียงกำจัด Anomaly** -> ตัดภาพกลับมา รถคันนั้นและบัตรผ่านหายไปจากฉากและดำเนินเกมต่อ
- **Hidden Admin / Debug Panel (`Shift + F1`):** ปุ่มลัดลับสำหรับทีมผู้พัฒนา (ซ่อนข้อความบอกใบ้บนหน้าจอ HUD) กด `Shift + F1` เพื่อเปิด/ปิดหน้าต่างควบคุมสำหรับเปลี่ยนเวลา/Wave, ปรับความเร็วเวลา, เสกรถแยกตามประเภท, ปลดล็อกอุปกรณ์ทั้งหมด, ทดสอบ Jumpscare และทริกเกอร์ฉากจบทันที

### Consequences & Game Endings (Strict Rules)
1. **กำจัดคนปกติ (Eliminate Normal NPC — ทั้งแบบ Valid และ Invalid):**
   - **ผลลัพธ์:** **Game Over ทันที!** ตัดเข้าฉากจบพิเศษที่ **องค์กรรัฐบาลบุกเข้ามาจับกุมผู้เล่น** ฐานสังหารประชาชนผู้บริสุทธิ์ (`Lose_KilledInnocent`)
2. **ทิ้งเอกสารสำคัญของรัฐลงถังขยะซ้ำ (Dereliction of Duty):**
   - **ผลลัพธ์:** ทิ้งครั้งที่ 1 เอกสารจะพิมพ์คืนที่ตู้พร้อมคำเตือนจากรัฐ / ทิ้งซ้ำครั้งที่ 2 **Game Over ทันที!** ถูกจับกุมข้อหาละเลยหน้าที่ (`Lose_DerelictionOfDuty`)
3. **ปล่อย Anomaly เข้าหมู่บ้าน (Allow Anomaly):**
   - **ผลลัพธ์:** เกมจะดำเนินต่อไปตามปกติ **ไม่มีอะไรเกิดขึ้นระหว่างกะ** เพื่อสร้างความระแวง แต่จะไป **เฉลยตอนจบกะ (06:00 น.)** ว่าหมู่บ้านถูกแทรกซึมและผู้เล่นแพ้ (`Lose_Infiltrated`)
4. **ไล่คนปกติที่เอกสารถูกต้องกลับ (Deny Valid Normal) หรือ ปล่อยคนเอกสารผิดเข้า (Allow Invalid Normal):**
   - **ผลลัพธ์:** บันทึกเป็นความผิดพลาด (Mistake Count) ส่งผลต่อเกรด/ผลการประเมินตอนจบกะ (06:00 น.) แต่ไม่ทำให้ Game Over ทันที
5. **ผ่านกะ 06:00 น. และตอกบัตรออกงาน โดยไม่ปล่อย Anomaly เข้าหมู่บ้านเลย (และตรวจรถอย่างน้อย 1 คัน):**
   - **ผลลัพธ์:** **Win (Shift Complete)** (`Win_ShiftComplete`)
6. **ปล่อยเวลาผ่านไปจนจบกะ 06:00 น. แล้วตอกบัตรออกงาน โดยไม่ทำหน้าที่ตัดสินใจรถเลยแม้แต่คันเดียว (0 Cars Processed):**
   - **ผลลัพธ์:** **Secret Ending — ถูกไล่ออกเพราะขี้เกียจเกิน (`Secret_FiredForLaziness`)**

---

## 4. Anomaly & Case Database (Demo Scope — 20 Cases in GreyboxTestScene)
*หมายเหตุ: ใน Demo เน้นใช้ Texture/สีวัสดุ, แสงไฟ, เสียง, เอกสาร และ UI/Dialogue เป็นหลัก เพื่อลดภาระการปั้น Animation ที่ซับซ้อน*

- **Normal (Valid — 6 Registered Village Residents, เข้าได้คนละ 1 ครั้งต่อกะ):**
  1. *Somchai Jaidee:* บ้าน `101/4` | ทะเบียน `AB-1234` (`White Sedan`)
  2. *Wipa Raksangob:* บ้าน `102/8` | ทะเบียน `CD-5678` (`Black SUV`)
  3. *Anan Sukjai:* บ้าน `105/2` | ทะเบียน `EF-9012` (`Blue Sedan`)
  4. *Nida Chaiyaporn:* บ้าน `108/1` | ทะเบียน `GH-3456` (`Silver Hatchback`)
  5. *Thana Boonsri:* บ้าน `110/5` | ทะเบียน `MN-4321` (`Red Pickup`)
  6. *Ploy Srisuk:* บ้าน `112/7` | ทะเบียน `PQ-8765` (`Cream Compact`)
  *(หากลูกบ้านคนใดผ่านเข้าหมู่บ้านไปแล้ว และมีรถทะเบียนเดียวกันเข้ามาซ้ำอีก ระบบ `ResidentDatabase` + `GameManager` จะปรับสถานะคันที่มาซ้ำเป็น **Runtime Doppelgänger Anomaly** อัตโนมัติ)*
- **Normal (Invalid - Rare — 3 Cases, ต้องกด Deny ห้ามยิง!):**
  7. *Expired Pass (`Kittipong`, `JK-7711`):* บัตรผ่านหมดอายุ
  8. *Unregistered Rental (`Wipa`, `LM-2044`):* ลูกบ้านขับรถเช่าที่ยังไม่ลงทะเบียนใน `ResidentList`
  9. *Typo on Pass (`Prasert`, `PR-5521`):* ชื่อหมู่บ้านบนบัตรสะกดผิด (`Night Stnad`)
- **Wave 1 Anomalies (18:00 – 22:00):**
  10. *Fake Plate (`Hybrid_Anomaly`):* ป้ายทะเบียนหน้า `AB-1234` / หลัง `XX-9999` ไม่ตรงกัน
  11. *Hit & Run (`Vehicle_Anomaly`):* กันชนหน้ามีคราบเลือด (`EF-9012`) แต่คนขับพูดจาปกติอ้างว่าเพิ่งกลับจากซื้อของ
  12. *Color Mismatch Vehicle (`Vehicle_Anomaly`):* คนขับและทะเบียนเป็น `Somchai (AB-1234)` พูดจาปกติ แต่ตัวรถเป็นสี **Matte Black** (ไม่ตรงกับ `White Sedan` ใน `ResidentList`)
- **Wave 2 Anomalies (22:00 – 02:00):**
  13. *Stowaway (`Hybrid_Anomaly`):* ใช้ `Flashlight` ส่องเบาะหลัง (`ST-8822`) จะเห็นหุ่นคนซ่อนตัว + ทริกเกอร์ Jumpscare เบาๆ แต่คนขับอ้างว่ามาคนเดียว
  14. *Trunk Blood Leak (`Vehicle_Anomaly`):* มีคราบเลือดไหลออกจากท้ายรถ (`GH-3456`) แม้คนขับจะพูดจาปกติ
  15. *Possessed Red Headlights (`Vehicle_Anomaly`):* ไฟหน้ารถเรืองแสงสีแดงผิดธรรมชาติ (`CD-5678`)
  16. *Doppelgänger (`NPC_Anomaly`):* ข้อมูลตรงกับ `Somchai (AB-1234)` ทุกอย่าง แต่พูดจาเหมือนหุ่นยนต์ท่องจำ
- **Wave 3 Anomalies (02:00 – 06:00):**
  17. *Ghost Driver (`Hybrid_Anomaly`):* เบาะคนขับว่างเปล่า (`GH-0000`) มีเพียงเสียงซ่าจากวิทยุตอบโต้
  18. *Mimic (`Hybrid_Anomaly`):* ตัวรถมีคราบเมือกสีดำ (`MM-6666`) กดถามจี้จุดพิรุธครั้งที่ 2+ จะทริกเกอร์ Jumpscare
  19. *Beast Claw Car (`Vehicle_Anomaly`):* ตัวรถมีรอยกรงเล็บขนาดใหญ่ข้างรถ (`EF-9012`)
  20. *The Cult / Intruder (`Hybrid_Anomaly`):* รถตู้สีดำทึบไม่มีป้ายทะเบียน (`NONE / NONE`) ไม่ตอบคำถามใดๆ พูดแค่ *"Open the gate."*

---

## 5. GI262 Data Structures & Algorithms Architecture
1. **`Queue<VehicleDataSO>` (FIFO Queue — `VehicleSpawner.cs`):** จัดคิวรถยนต์ที่สุ่มเตรียมเข้าด่านตรวจตามลำดับก่อน-หลัง (`Enqueue` $O(1)$, `Dequeue` $O(1)$)
2. **`Dictionary<string, ResidentRecord>` (Hash Table — `ResidentDatabase.cs`):** ค้นหาและตรวจสอบทะเบียนลูกบ้านจาก `ResidentList` ด้วยความเร็วเฉลี่ย $O(1)$
3. **`HashSet<string>` (Hash Set — `ResidentDatabase.cs` & `AIPartnerManager.cs`):** บันทึกทะเบียนรถที่ผ่านเข้าหมู่บ้านแล้วเพื่อตรวจจับ **Doppelgänger** และเก็บ ID ของ Quest ที่ทำสำเร็จแล้วด้วยความเร็วเฉลี่ย $O(1)$
4. **`N-ary Tree` (`DialogueTree` / `DialogueNode` — `DialogueTree.cs` & `DialogueUI.cs`):** โครงสร้างต้นไม้บทสนทนาซักถาม NPC แบบแตกแขนงจาก `Root` (Greeting) ไปยังกิ่งคำถามและ Subtree กดดันจี้จุดพิรุธ 3 ระดับ (Traversal $O(1)$ ต่อโหนด)
5. **`Stack<DocumentDataSO>` (LIFO Bounded Stack, Cap = 1 — `TrashBinInteractable.cs`):** เก็บเฉพาะเอกสารแผ่นล่าสุดที่เพิ่งทิ้งลงถังขยะ (`Clear` + `Push` / `Pop` $O(1)$)
6. **`Array` (`VehicleWaypoint[]`) & `List<T>` (`VehicleController.cs`, `EquipmentManager.cs`, `AIPartnerManager.cs`):** เก็บจุดตรวจรอบรถ 4 จุดคงที่ ($O(n)$ Iteration) และช่องอุปกรณ์มือขวา 1–3 ($O(1)$ Index Access)

---

## 6. AI Coding & Architecture Standards (Unity 6 URP)
1. **Modular & Scalable:** เขียนโค้ดแยกความรับผิดชอบชัดเจน (SOLID) เพื่อรองรับการขยายจาก Demo เป็นเกมเต็มในอนาคต
2. **Data-Driven Design:** ใช้ `ScriptableObject` สำหรับสร้างข้อมูล `VehicleDataSO`, `NPCDataSO`, `AnomalyDataSO`, `QuestDataSO`, `DocumentDataSO`, และ `ItemDataSO` เพื่อให้ทีมสามารถเพิ่มเคสใหม่ๆ ใน Inspector ได้โดยไม่ต้องแก้โค้ด
3. **Unity 6 Input & URP:** ใช้ Unity New Input System (`UnityEngine.InputSystem`) และวัสดุ/แสงแบบ URP
4. **Clear Setup Instructions:** ทุกครั้งที่สร้างหรือแก้ไขสคริปต์ C# ให้สรุปขั้นตอนการสร้าง GameObject, การลากใส่ Component และการผูก Reference ใน Unity Inspector แบบกระชับท้ายคำตอบเสมอ

---

## 7. UI & TextMeshPro Localization Constraint (IMPORTANT)
- **Language Policy (English Only for In-Game UI):** ข้อความทั้งหมดที่แสดงผลในเกมผ่าน `TMP_Text` หรือ UI (เช่น บทสนทนา NPC, รายละเอียดในเอกสาร/บัตรผ่าน, ชื่อ Quest, ข้อความวิทยุจากเพื่อน AI, ปุ่มกด และหน้าจอ Ending) **ต้องเขียนเป็นภาษาอังกฤษ (English) เท่านั้น** เพื่อป้องกันปัญหาฟอนต์ Default ของ TextMeshPro แสดงผลเป็นสี่เหลี่ยม (`□□□`)
