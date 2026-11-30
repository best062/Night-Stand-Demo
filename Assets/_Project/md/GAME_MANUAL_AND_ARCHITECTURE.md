# GAME_MANUAL_AND_ARCHITECTURE.md — Night Stand (Complete System & GI262 Reference)

## 1. ภาพรวมเกมและวิธีเล่น (How to Play & Core Gameplay Loop)

**Night Stand** เป็นเกมแนว *First-Person Anomaly Detection & Security Checkpoint Simulation* ที่ผสมผสานการสืบสวนเอกสาร (คล้าย *Papers, Please*) เข้ากับบรรยากาศกะดึกแนว *Light Horror*

### ลำดับการเล่นตั้งแต่เริ่มจนจบกะ (Step-by-Step Gameplay Flow)
1. **ช่วงก่อนเข้างาน (17:30 – 18:00 น. — Pre-Shift Clock-In):**
   - เริ่มเกมผู้เล่นจะมาถึงป้อมยามเวลา **17:30 น.** (ก่อนเข้างาน 30 นาที) โดย **นาฬิกาจะเริ่มเดินทันที** จาก `17:30 -> 18:00 น.` (ช่วงนี้รถจะยังไม่สามารถเกิดได้เด็ดขาด)
   - เมื่อถึงเวลา **18:00 น.** เวลาจะหยุดรอ และมี **Waypoint สีเหลือง** นำทางไปยัง **ตู้เครื่องตอกบัตรและรับภารกิจ (`ShiftTerminalBox`)** ในป้อมยาม
   - **ตอกบัตรประชาชน:** ผู้เล่นมีบัตรประชาชนติดตัวอยู่แล้ว (ไม่ต้องถือในมือ) เดินไปกด `E` ที่ตู้ครั้งแรกเพื่อ **เสียบบัตรเข้าไปในเครื่อง** และกด `E` อีกครั้งเพื่อ **ดึงบัตรเก็บคืน** -> ระบบจะปลดล็อกให้เริ่มเกมหลัก **Wave 1 (18:00 น.)** และเรียกรถคันแรกเข้ามา
2. **จังหวะการเกิดรถ, ไม้กั้น 2.25 วินาที และคิวรถรอต่อท้าย (`VehicleSpawner`, `GateController`):**
   - **ไม้กั้น (`GateController`):** ใช้เวลาหมุนขึ้น-ลง **2.25 วินาที** (`+80°`) เมื่อกด `Allow` รถจะรอจนกว่าไม้กั้นจะยกขึ้นสุดก่อนจึงจะออกตัว และต้องรอให้รถขับพ้นไม้กั้นไปเต็มคันก่อนจึงจะเอาไม้กั้นลงได้
   - **เวลาพักระหว่างรถแต่ละคัน:** เมื่อไม่มีรถต่อท้าย ระบบจะสุ่มเว้นช่วงพัก **`5 – 13 วินาทีจริง`** เพื่อให้ผู้เล่นมีเวลาตรวจเอกสาร/ทำเควสต์
   - **รถมาจอดรอต่อท้าย (สูงสุด 1 คัน):** ทุกๆ **20 นาทีในเกม** หากมีรถจอดตรวจอยู่ที่หน้าด่านและยังไม่มีรถต่อท้าย จะสุ่มโอกาส **1% (Wave 1) / 10% (Wave 2) / 25% (Wave 3)** ให้มีรถขับมาจอดรอต่อท้ายได้อีก 1 คัน (ขยับเข้ามาตรวจทันทีเมื่อคันหน้าขับพ้นไม้กั้นเต็มคัน)
3. **การรับบัตรผ่านจากคนขับรถ (Pass Handover Flow):**
   - เมื่อรถมาจอดหน้าไม้กั้น คนขับจะยื่นบัตรผ่าน (`DriverPassHandout`) ออกมาที่หน้าต่างรถ
   - ผู้เล่นเดินไปกด `E` รับบัตรที่หน้าต่างรถ (หรือกดปุ่ม `Take Entry Pass` ในหน้าต่าง Dialogue) -> บัตรผ่านจะไปปรากฏบนโต๊ะในป้อมยาม
3. **การถือเอกสาร & ระบบ Inspector 2 รูปแบบ (`G` และ `F`):**
   - อุปกรณ์และเอกสารทุกชิ้นบนโต๊ะ (`Resident List`, `Vehicle Entry Pass`, `Side Quest Intel Paper`) **สามารถกด `E` เพื่อหยิบขึ้นมาถือในมือขวาได้**
   - ขณะถือเอกสารในมือ:
     - **คลิกซ้าย (`Left Click`):** เปิดหน้าต่างอ่านข้อความ 2D Overlay (`DocumentViewerUI`)
     - **กด `G` (CS2 / Valorant Flourish Inspect):** หมุนควงและพลิกดูอุปกรณ์/เอกสารในมือขวาแบบคล่องตัว
     - **กด `F` (360° Clue Investigation Mode):** ดึงของที่ถือมาไว้กลางจอพร้อมไฟส่องสว่าง หมุนดูได้ **360 องศาทุกทิศทาง** (ลากเมาส์หรือกด `WASD/QE` และซูมด้วย `Scroll Wheel`) เพื่อตรวจสอบ **ตราประทับลับ/ข้อความที่ซ่อนอยู่ด้านหลังกระดาษ หรือใต้ฐานอุปกรณ์**
     - **กด `Q` (หรือกดเลข `1-2-3` สลับอุปกรณ์):** วางเอกสารในมือกลับลงบนจุดเดิมบนโต๊ะป้อมยามอัตโนมัติ
4. **ระบบ Side Quest ข้อมูลด่วนจากรัฐ & การคัดแยกเอกสารปลอม (Trash Bin):**
   - **กฎการเกิด Side Quest:** สุ่มโอกาสเกิดต่อ **1 ชั่วโมงในเกม** ตามระดับ Wave (**2.5% ใน Wave 1 / 25% ใน Wave 2 / 100% ใน Wave 3**) และ **เกิดได้สูงสุดเพียง 1 อันต่อ Wave เท่านั้น** (หาก Wave ก่อนหน้ายังไม่เคลียร์ เควสต์ใหม่จะยังไม่เกิดซ้อนทับ)
   - ระหว่างกะ เพื่อนร่วมงาน AI (`AIPartnerManager`) จะแจ้งเตือนผ่านวิทยุเมื่อมีภารกิจด่วนส่งมา พร้อมเปิด **Waypoint ที่ตู้ `ShiftTerminalBox`**
   - เมื่อผู้เล่นเดินไปกด `E` ที่ตู้ Terminal:
     - Side Quest จะเริ่มทำงาน และ **เอกสารคำใบ้ (`Side Quest Intel`) จะถูกพิมพ์ออกมาวางบนโต๊ะทันที**
     - หากเป็นภารกิจจริง รถต้องสงสัยจากข้อมูลรัฐจะถูกส่งเข้าคิว (`Queue<VehicleDataSO>`) เพื่อขับเข้ามาให้ตรวจ
     - **เอกสารหลอก (Fake Intel):** เอกสารบางฉบับเป็นข้อมูลปลอมที่แฮกเข้ามา (เมื่อหยิบแล้วกด `F` หมุนดูด้านหลังกระดาษ 360 องศา จะพบตราประทับเตือน `FORGERY / FAKE INTEL - DISCARD IN TRASH BIN`)
       - หากนำเอกสารหลอกไปทิ้งถังขยะ (`TrashBinInteractable`) จะผ่าน Side Quest ทันที
       - หากเพิกเฉยไม่ทิ้งเอกสารหลอก จะไม่มีบทลงโทษ แต่หากหลงเชื่อทำตามคำสั่งปลอม (เช่น เผลอยิงลูกบ้านตามคำสั่งปลอม หรือเปิดรับรถผิดตามคำสั่งปลอม) จะถูกลงโทษตามกฎของรถคันนั้นทันที
     - **บทลงโทษการทิ้งเอกสารสำคัญของรัฐ (Real State Intel) & ระบบกู้คืนล่าสุดจากถังขยะ (`Stack<DocumentDataSO>` ความจุ 1 ชิ้น):**
       - ในถังขยะใช้ `Stack<DocumentDataSO>` เก็บ **เฉพาะเอกสารชิ้นล่าสุดที่เพิ่งทิ้งเพียง 1 ชิ้นเท่านั้น** (เมื่อทิ้งชิ้นใหม่ ชิ้นก่อนหน้าในถังขยะจะถูกลบทิ้งทันที เก็บกลับมาไม่ได้)
       - หากเผลอทิ้งเอกสารจริงของรัฐ **ครั้งที่ 1**: ตู้ `ShiftTerminalBox` จะขึ้นแจ้งเตือนให้เดินไปกดรับเอกสารที่ทิ้งไปกลับมาวางบนโต๊ะ พร้อมแสดงหน้าต่างคำเตือนจากรัฐเรื่องการละเลยหน้าที่ (หรือสามารถกด `E` ดึงเอกสารล่าสุดกลับจากถังขยะด้วย `Stack.Pop()`)
       - หากยังเผลอทิ้งเอกสารจริงของรัฐ **ครั้งที่ 2**: รัฐจะบุกเข้าจับกุมผู้เล่นทันทีในข้อหา **ละเลยหน้าที่ (`Lose_DerelictionOfDuty` — ฉากจบที่ 4)**
   - **รหัสตู้เซฟลับใต้ฐานอุปกรณ์ 3 ชิ้น (`F` 360° Inspect) & ตู้เซฟในป้อมยาม (`SafeBoxInteractable`):**
     - เมื่อถืออุปกรณ์แต่ละชิ้นแล้วกด `F` หมุนดู 360 องศาที่ด้านล่าง จะพบรหัสตู้เซฟ 4 หลักแบ่งเป็น 3 ส่วน:
       - `Flashlight` (ช่อง 1): `SAFE CODE [1/3]: 4 8 - -`
       - `Key` (ช่อง 2): `SAFE CODE [2/3]: - - 2 -`
       - `Eliminator` (ช่อง 3): `SAFE CODE [3/3]: - - - 9 (SAFE: 4829)`
     - นำรหัส `4829` ไปกดที่ตู้เซฟ (`Booth_SafeBox`) ในป้อมยามผ่านหน้าจอ `SafeKeypadUI` เพื่อปลดล็อกเปิดประตูตู้เซฟได้จริง (ในโหมดทดสอบ Greybox ภายในตู้เซฟจะยังไม่มีไอเทม)
   - **การเปิดไม้กั้นค้างไว้ (`GateController`):**
     - หากผู้เล่นกดปุ่มสีเขียว (`Allow`) ขณะที่ไม่มีรถจอดรออยู่ ไม้กั้นจะถูก **เปิดค้างไว้** พร้อมคำเตือนให้ระวัง (กดปุ่มสีแดง `Deny` เพื่อเอาไม้กั้นลงได้) และหากมีรถขับเข้ามาในขณะที่เปิดไม้กั้นค้างไว้ รถจะขับผ่านเข้าหมู่บ้านไปทันทีโดยคิดผลลัพธ์ตาม Gameplay ปกติของรถคันนั้น (หากเป็นรถเอกสารผิด = `MistakeCount + 1`, หากเป็น Anomaly = `AnomaliesInfiltratedCount + 1`)
5. **การซักถามและตรวจรอบตัวรถ:**
   - เดินตรวจจุด Waypoint รอบรถ (ป้ายทะเบียนหน้า-หลัง, รอยเลือด, คราบเมือก, ไฟหน้าสีแดง, เบาะหลัง, ท้ายรถ)
   - กด `E` คุยกับคนขับผ่านระบบ **Branching Dialogue Tree** (ถามชื่อ/บ้านเลขที่, ถามจุดประสงค์, ถามจี้จุดพิรุธ)
6. **การคืนบัตรและตัดสินใจ 3 ทางเลือก:**
   - **กรณีคนปกติหรือเอกสารมีปัญหา (`Normal_Valid` / `Normal_Invalid`):** ผู้เล่นต้องเดินไปคุยกับคนขับเพื่อกด **`Return Pass` (คืนบัตร)** ก่อนเสมอ จึงจะกลับมาในป้อมเพื่อกดปุ่มสีเขียว (**Allow**) หรือสีแดง (**Deny**) ได้
   - **กรณีเป็น `Anomaly` (ทั้งคนผิดปกติและตัวรถผิดปกติ):** ไม่ต้องคืนบัตร ให้กดเลข `3` ถือ **`Eliminator`** เล็งที่รถแล้วคลิกซ้าย -> เล่น Particle/SFX -> **ตัดเข้าฉากดำ (Fade to Black)** -> รถและบัตรผ่านถูกทำลายหายไปจากฉากทันที
7. **การตอกบัตรออกงานตอนจบกะ (06:00 น. — Shift Clock-Out):**
   - เมื่อเวลาเดินครบถึง **06:00 น.** ตู้ `ShiftTerminalBox` จะขึ้น Waypoint นำทางอีกครั้ง
   - ผู้เล่นต้องเดินไปกด `E` เสียบบัตรประชาชนตอกออกงาน และกด `E` เก็บบัตรคืน จึงจะสรุปผลกะและเข้าสู่ฉากจบ (`EndingManager`)

---

## 2. รายละเอียดระบบทั้งหมดในโปรเจกต์ (System Architecture Breakdown)

1. **Pre-Shift & Time/Wave System (`TimeWaveManager.cs`, `ShiftTerminalBox.cs`, `DigitalClockUI.cs`):**
   - จัดการเวลาเริ่ม `17:30 น.` (เดินเวลา 15 วินาทีจริงถึง 18:00 น. แล้วหยุดรอตอกบัตร ID Card โดยไม่นับรวมในเวลากะหลัก) -> เริ่มกะหลัก **9 นาทีจริง (`540 วินาที`)** สำหรับเวลา `18:00 – 06:00 น.` แบ่งเป็น 3 Waves เท่ากัน Wave ละ 3 นาที (Wave 1: 18:00–22:00, Wave 2: 22:00–02:00, Wave 3: 02:00–06:00)
2. **Dynamic Waypoint System (`VehicleWaypoint.cs`, `ShiftTerminalBox.cs`):**
   - Wave 1 แสดงกรอบนำสายตาจุดพื้นฐาน (`Front`, `DriverWindow`) ส่วน Wave 2–3 ซ่อนจุดพื้นฐานและแสดงเฉพาะจุดตรวจใหม่ (`BackSeat`, `Trunk`) รวมถึง Waypoint นำทางบนตู้ Terminal
3. **Equipment, Holdable Documents & Dual Inspector (`EquipmentManager.cs`, `ItemInspectorController.cs`, `DocumentInteractable.cs`):**
   - รองรับการถืออุปกรณ์ 3 ช่อง (`1: Flashlight`, `2: Key`, `3: Eliminator`) และการหยิบเอกสารทุกแผ่นบนโต๊ะขึ้นมาถือในมือขวา พร้อมระบบหมุนโชว์ `G` และหมุนหาคำใบ้ 360° `F`
4. **AI Partner, 5–6 Government Side Quests & Trash Bin (`AIPartnerManager.cs`, `QuestDataSO.cs`, `TrashBinInteractable.cs`):**
   - มี Main Quest (อยู่รอดถึง 06:00 น.) และ Side Quests ข้อมูลด่วนจากรัฐ 6 เควสต์ (ครอบคลุมทั้งรถคนนอกหมู่บ้านต้องสงสัย, รถ Anomaly อันตรายระดับรัฐ, ตู้ล็อกเกอร์, และเอกสารคำสั่งปลอมที่ต้องนำไปทิ้งถังขยะ)
5. **Entity Classification (`NPCStatus` & `AnomalyCategory`):**
   - `Normal_Valid` (ลูกบ้านจริง 6 คัน เข้าได้คนละ 1 ครั้งต่อกะ) -> **Allow**
   - `Normal_Invalid` (คนปกติแต่บัตรหมดอายุ/รถเช่าไม่ลงทะเบียน/สะกดผิด/บุคคลต้องสงสัยนอกหมู่บ้าน) -> **Deny** *(ห้ามยิง)*
   - `Anomaly` (`NPC_Anomaly`, `Vehicle_Anomaly`, `Hybrid_Anomaly` และ `Runtime Doppelgänger`) -> **Eliminate**
6. **5 Endings & In-Game Admin Panel (`GameManager.cs`, `EndingManager.cs`, `AdminPanelUI.cs`, `NightSkyboxController.cs`):**
   - **Ending 1 (Instant Arrest - Killed Innocent):** เผลอยิงคนปกติ (`Normal_Valid` / `Normal_Invalid`) -> ถูกจับกุมทันที
   - **Ending 2 (Instant Arrest - Dereliction of Duty):** ทิ้งเอกสารสำคัญของรัฐลงถังขยะซ้ำเป็นครั้งที่ 2 หลังได้รับคำเตือน -> ถูกจับกุมข้อหาละเลยหน้าที่ทันที
   - **Ending 3 (Bad Ending - Infiltrated):** ถึง 06:00 น. และตอกบัตรออกงาน แต่มี Anomaly หลุดเข้าหมู่บ้าน
   - **Ending 4 (Good Ending - Shift Complete):** ถึง 06:00 น. และตอกบัตรออกงาน ไม่มี Anomaly หลุดเลย (และตรวจรถอย่างน้อย 1 คัน) พร้อมประเมินเกรด `S / A / B / C`
   - **Ending 5 (Secret Ending - Fired for Extreme Laziness):** ตอกบัตรเข้างานแล้วปล่อยเวลาไหลไปจนถึง 06:00 น. แล้วตอกบัตรออกงาน โดยไม่ทำหน้าที่ตัดสินใจรถเลยแม้แต่คันเดียว (`Allow + Deny + Eliminate == 0`) -> ถูกกรรมการหมู่บ้านไล่ออกทันทีเพราะขี้เกียจเกิน
   - กดคีย์ลัดลับ **`Shift + F1`** (ไม่มีข้อความแสดงบน HUD) เพื่อเปิดหน้าต่าง Developer Admin Panel สำหรับควบคุมและทดสอบทุกอย่างในเกมแบบเรียลไทม์ (และมี `NightSkyboxController` เปลี่ยนสีท้องฟ้าตามเวลา 17:30 – 06:00 น.)
7. **Pause & Settings Menu, Lighting & Audio (`GameSettingsManager.cs`, `SettingsMenuUI.cs`, `GreyboxAudioSynthesizer.cs`):**
   - กด **`ESC` (หรือ `P`)** เปิดหน้าต่าง **Game Settings & Pause** (หยุดเวลา `Time.timeScale = 0` ชั่วคราว และบันทึกค่าลง `PlayerPrefs` อัตโนมัติ)
   - ปรับแต่งได้ครบทั้ง **Master Volume**, **Night Ambience / BGM**, **Sound Effects (SFX)**, **Mouse Sensitivity**, **Invert Mouse Y**, **Field of View (FOV)**, **Camera Shake**, **Night Scene Brightness**, **Fullscreen / Windowed**, และ **VSync** พร้อมปุ่ม `Resume Shift`, `Reset Defaults`, `Restart Shift`, `Quit Game`

---

## 3. Class Diagram (Mermaid — ตรงกับโค้ดจริง 100%)

สามารถคัดลอกโค้ด Mermaid ด้านล่างไปวางใน **draw.io** (`Arrange > Insert > Advanced > Mermaid...`) ได้ทันที:

```mermaid
classDiagram
    direction TB

    class IInteractable {
        <<interface>>
        +string InteractionPrompt
        +Interact(GameObject interactor) void
    }

    class ILockable {
        <<interface>>
        +bool IsLocked
        +TryUnlock(GameObject user, string keyId) bool
    }

    class FirstPersonController {
        -Transform playerCamera
        -EquipmentManager equipmentManager
        +IInteractable CurrentInteractable
        +bool IsGameplayInputEnabled
        +SetGameplayInputEnabled(bool enabled) void
    }

    class EquipmentManager {
        -Transform rightHandAnchor
        -List~EquipmentSlot~ slots
        +EquipmentItemBase CurrentItem
        +DocumentInteractable HeldDocument
        +EquipSlot(int index) void
        +HoldDocument(DocumentInteractable doc) void
        +ReturnHeldDocumentToDesk() void
        +DiscardHeldSideQuestDocument() void
        +TryUseCurrentItem() bool
    }

    class ItemInspectorController {
        +bool Is360Inspecting
        +bool IsFlourishing
        +TriggerFlourishInspect() void
        +Enter360Inspect() void
        +Exit360Inspect() void
    }

    class EquipmentItemBase {
        <<abstract>>
        #ItemDataSO itemData
        +OnEquip(EquipmentManager manager) void
        +OnUnequip() void
        +TryUse()* bool
    }

    class FlashlightItem {
        -Light spotLight
        +bool IsOn
        +TryUse() bool
    }

    class KeyItem {
        -string keyId
        +TryUse() bool
    }

    class EliminatorItem {
        -ParticleSystem fireParticle
        +TryUse() bool
    }

    class ShiftTerminalBox {
        +TerminalClockState ClockState
        +Interact(GameObject interactor) void
        +RefreshWaypointVisibility() void
    }

    class TrashBinInteractable {
        +Interact(GameObject interactor) void
    }

    class DocumentInteractable {
        +DocumentInteractable ActiveDeskVehiclePass$
        -DocumentDataSO documentData
        -TMP_Text backSideClueTextMesh
        +bool IsHeldInHand
        +AttachToHand(Transform handAnchor) void
        +ReturnToDeskSpot() void
        +OpenOverlayView() void
        +Interact(GameObject interactor) void
    }

    class DriverPassInteractable {
        -VehicleController vehicleController
        +Interact(GameObject interactor) void
    }

    class NPCDialogueInteractable {
        -VehicleController vehicleController
        +int SuspiciousPressCount
        +Interact(GameObject interactor) void
    }

    class LockedTarget {
        +bool IsLocked
        +Interact(GameObject interactor) void
        +TryUnlock(GameObject user, string keyId) bool
    }

    class GateButton {
        -GateButtonType buttonType
        -GateController gateController
        +Interact(GameObject interactor) void
    }

    class GameManager {
        +GameManager Instance$
        +int MistakeCount
        +int AnomaliesInfiltratedCount
        +bool IsGameOver
        +RegisterVehicleDecision(VehicleDataSO vehicle, PlayerDecision decision) void
    }

    class TimeWaveManager {
        +GameWave CurrentWave
        +bool IsPreShift
        +EnterPreShiftState() void
        +ClockInAndStartShift() void
        +StartShift() void
    }

    class ResidentDatabase {
        +ResidentDatabase Instance$
        -Dictionary~string, ResidentRecord~ residentRegistry
        -HashSet~string~ enteredPlatesHistory
        +TryGetResident(string plate, out ResidentRecord record) bool
        +RegisterVehicleEntry(string plate) void
        +IsDoppelganger(string plate) bool
    }

    class AIPartnerManager {
        +AIPartnerManager Instance$
        -QuestDataSO mainQuest
        -List~QuestDataSO~ sideQuests
        -HashSet~string~ completedQuestIds
        +QuestDataSO ActiveSideQuest
        +QuestDataSO PendingTerminalQuest
        +AcceptPendingQuestFromTerminal() void
        +HandleSideQuestDocumentTrashed(DocumentDataSO doc) void
        +NotifyVehicleDecision(VehicleDataSO vehicle, PlayerDecision decision) void
    }

    class DeskItemSpawner {
        -List~DeskSpawnEntry~ spawnEntries
        +SpawnAllInitialItems() void
        +SpawnSideQuestDocument(DocumentDataSO docData) GameObject
    }

    class VehicleSpawner {
        -Queue~VehicleDataSO~ vehicleQueue
        -List~VehicleDataSO~ vehiclePool
        +VehicleController CurrentVehicle
        +EnqueueUpcomingVehicles(int count) void
        +EnqueueSuspectVehicle(VehicleDataSO suspectVehicle) void
        +SpawnNextVehicle() void
    }

    class GateController {
        -VehicleSpawner vehicleSpawner
        +AllowCurrentVehicle(bool bypassPassCheck) void
        +DenyCurrentVehicle(bool bypassPassCheck) void
    }

    class VehicleController {
        -VehicleWaypoint[] waypoints
        +VehicleDataSO VehicleData
        +bool HasDriverHandedPass
        +bool HasReturnedPassToDriver
        +TakePassFromDriver() void
        +ReturnPassToDriver() void
        +AllowPass(Transform exitPoint) void
        +DenyEntry(Transform returnPoint) void
        +EliminateAndRemove() void
    }

    class VehicleWaypoint {
        -VehicleWaypointType waypointType
        +UpdateVisibility(GameWave wave, bool isWaiting) void
        +Interact(GameObject interactor) void
    }

    class DialogueUI {
        +DialogueUI Instance$
        -DialogueTree dialogueTree
        -DialogueNode currentNode
        +StartDialogue(VehicleController vehicle, NPCDialogueInteractable interactable) void
    }

    class DialogueTree {
        +DialogueNode Root
        +BuildFromNPC(NPCDataSO npc)$ DialogueTree
    }

    class DialogueNode {
        +string NodeId
        +string ResponseLine
        +List~DialogueNode~ Children
        +GetChild(int index) DialogueNode
    }

    class VehicleDataSO {
        <<ScriptableObject>>
        +string FrontLicensePlate
        +string RearLicensePlate
        +NPCDataSO NpcData
        +bool IsVehicleAnomaly
        +AnomalyCategory AnomalyCategory
        +AnomalyDataSO VehicleAnomalyData
        +NPCStatus EffectiveStatus
    }

    class NPCDataSO {
        <<ScriptableObject>>
        +string NpcName
        +NPCStatus Status
        +AnomalyDataSO AnomalyData
    }

    class AnomalyDataSO {
        <<ScriptableObject>>
        +string AnomalyName
        +GameWave AppearWave
        +string VehicleClue
    }

    class DocumentDataSO {
        <<ScriptableObject>>
        +string DocumentTitle
        +string HiddenBackClueText
        +bool IsSideQuestDocument
        +bool IsFakeDocument
    }

    class QuestDataSO {
        <<ScriptableObject>>
        +string QuestId
        +string QuestTitle
        +DocumentDataSO QuestIntelDocument
        +VehicleDataSO SuspectVehicleData
        +bool IsFakeIntelQuest
    }

    FirstPersonController --> EquipmentManager : manages
    FirstPersonController --> ItemInspectorController : G & F inspect
    FirstPersonController ..> IInteractable : raycasts
    EquipmentManager o-- EquipmentItemBase : slots 1-3
    EquipmentManager --> DocumentInteractable : holds in hand
    ItemInspectorController --> EquipmentManager : inspects active transform

    EquipmentItemBase <|-- FlashlightItem
    EquipmentItemBase <|-- KeyItem
    EquipmentItemBase <|-- EliminatorItem

    IInteractable <|.. ShiftTerminalBox
    IInteractable <|.. TrashBinInteractable
    IInteractable <|.. DocumentInteractable
    IInteractable <|.. DriverPassInteractable
    IInteractable <|.. NPCDialogueInteractable
    IInteractable <|.. LockedTarget
    ILockable <|.. LockedTarget
    IInteractable <|.. GateButton
    IInteractable <|.. VehicleWaypoint

    ShiftTerminalBox --> TimeWaveManager : clocks in 18:00
    ShiftTerminalBox --> AIPartnerManager : accepts Side Quest
    TrashBinInteractable --> EquipmentManager : discards held doc
    TrashBinInteractable --> AIPartnerManager : verifies fake intel

    AIPartnerManager o-- QuestDataSO : tracks
    AIPartnerManager --> DeskItemSpawner : prints intel & rewards
    AIPartnerManager --> VehicleSpawner : enqueues suspect vehicle
    DeskItemSpawner ..> DocumentInteractable : spawns
    DocumentInteractable --> DocumentDataSO : reads front & 360 back clue

    GameManager --> TimeWaveManager : listens
    GameManager ..> ResidentDatabase : checks Doppelganger
    GameManager ..> AIPartnerManager : notifies decision

    VehicleSpawner o-- VehicleDataSO : Queue & Pool
    VehicleSpawner ..> VehicleController : instantiates
    GateController --> VehicleSpawner : gets CurrentVehicle
    GateController --> ResidentDatabase : registers entry
    GateButton --> GateController : triggers

    VehicleController o-- VehicleWaypoint : Array[4]
    VehicleController --> VehicleDataSO : uses
    DriverPassInteractable --> VehicleController : takes/returns pass
    VehicleDataSO o-- NPCDataSO : contains
    VehicleDataSO --> AnomalyDataSO : vehicleAnomaly
    NPCDataSO --> AnomalyDataSO : npcAnomaly
    ResidentDatabase --> DocumentDataSO : builds Dictionary

    NPCDialogueInteractable ..> DialogueUI : opens
    DialogueUI *-- DialogueTree : traverses
    DialogueTree *-- DialogueNode : root & children
```

---

## 4. โครงสร้างข้อมูลและอัลกอริทึมที่ใช้ในระบบ (Data Structures & Big-O Analysis)

| Data Structure | ไฟล์สคริปต์ที่ใช้งาน | หน้าที่การทำงานในระบบเกม | Time Complexity (Big-O) |
| :--- | :--- | :--- | :--- |
| **`Stack<DocumentDataSO>`** *(LIFO Bounded Stack, Cap = 1)* | `TrashBinInteractable.cs` | เก็บเฉพาะเอกสารแผ่นล่าสุดที่เพิ่งทิ้งลงถังขยะ (`Clear` + `Push` เมื่อทิ้งชิ้นใหม่ ทำให้ชิ้นเก่าหายไปทันที และ `Pop` เพื่อดึงชิ้นล่าสุดกลับคืน) | • `Push`: **$O(1)$** <br>• `Pop` / `Peek`: **$O(1)$** |
| **`Queue<VehicleDataSO>`** *(FIFO Queue)* | `VehicleSpawner.cs` | จัดคิวรถยนต์ปกติและรถต้องสงสัยจาก Side Quest รัฐบาล (`EnqueueSuspectVehicle`) เพื่อเรียกเข้าจุดตรวจตามลำดับก่อน-หลัง | • `Enqueue`: **$O(1)$** <br>• `Dequeue`: **$O(1)$** |
| **`Dictionary<string, ResidentRecord>`** *(Hash Table)* | `ResidentDatabase.cs` | จับคู่เลขทะเบียนรถ (Key) กับข้อมูลลูกบ้าน (Value) จาก `ResidentList` เพื่อค้นหาและตรวจสอบสิทธิ์การเข้าหมู่บ้าน | • Build: **$O(n)$** <br>• Lookup (`TryGetValue`): **$O(1)$** avg |
| **`HashSet<string>`** *(Hash Set)* | `ResidentDatabase.cs` <br>`AIPartnerManager.cs` | 1. เก็บประวัติทะเบียนรถที่ผ่านเข้าหมู่บ้านแล้ว เพื่อตรวจจับตัวปลอม (**Runtime Doppelgänger**) <br>2. เก็บ `QuestId` ที่ทำสำเร็จแล้ว ป้องกันการเริ่มซ้ำ | • `Add`: **$O(1)$** avg <br>• `Contains`: **$O(1)$** avg |
| **`N-ary Tree`** *(`DialogueTree` / `DialogueNode`)* | `DialogueTree.cs` <br>`DialogueUI.cs` | จัดเก็บโครงสร้างบทสนทนาซักถาม NPC แบบแตกแขนง จาก `Root` (ทักทาย) ไปยังกิ่งคำถามและ Subtree กดดันจี้จุดพิรุธ 3 ระดับ | • Build Tree: **$O(k)$** <br>• Branch Traversal (`GetChild`): **$O(1)$** ต่อโหนด |
| **`Array` (`VehicleWaypoint[]`)** | `VehicleController.cs` | เก็บจุดตรวจขนาดคงที่ 4 จุดรอบตัวรถ (`Front`, `DriverWindow`, `BackSeat`, `Trunk`) เพื่อวนลูปเปิด-ปิดตาม Wave 1–3 | • Access: **$O(1)$** <br>• Iteration (`RefreshWaypoints`): **$O(n)$** ($n=4$) |
| **`List<T>`** *(Dynamic Array)* | `EquipmentManager.cs` <br>`AIPartnerManager.cs` <br>`DeskItemSpawner.cs` | 1. เก็บช่องอุปกรณ์มือขวา `List<EquipmentSlot>` (1–3) <br>2. เก็บรายการภารกิจ `List<QuestDataSO>` (4–6 Side Quests) <br>3. เก็บรายการจุดเกิดไอเทมบนโต๊ะป้อมยาม | • Index Access (`EquipSlot`): **$O(1)$** <br>• Sequential Search: **$O(n)$** |
