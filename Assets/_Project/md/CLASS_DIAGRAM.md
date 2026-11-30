# Night Stand — Complete UML Class Diagrams

เอกสารนี้รวบรวม **Class Diagram ทั้งหมดของโปรเจกต์ Night Stand** ครอบคลุมครบทุกสคริปต์ทั้ง **45 ไฟล์ (62 Types: Classes, Abstract Classes, Interfaces, Structs, ScriptableObjects และ Enums)** แบ่งตามสถาปัตยกรรม 8 Namespaces เพื่อให้อ่านง่ายทั้งภาพรวมระบบใหญ่และรายละเอียดเชิงลึกของแต่ละโมดูล

> [!TIP]
> คุณสามารถดูภาพรวมความสัมพันธ์ทั้งหมดได้จาก **ส่วนที่ 1 (Master Architecture Class Diagram)** และดูรายละเอียด Attributes / Methods / Data Structures ของแต่ละคลาสได้ใน **ส่วนที่ 2–6** ด้านล่าง

---

## 1. Master System Architecture Overview (ภาพรวมทั้งโปรเจกต์)

```mermaid
classDiagram
    direction TB

    class IInteractable {
        <<interface>>
        +InteractionPrompt string
        +Interact(GameObject interactor)
    }

    class ILockable {
        <<interface>>
        +IsLocked bool
        +TryUnlock() bool
    }

    class GameManager {
        +Instance GameManager
        +RegisterVehicleDecision(VehicleDataSO, PlayerDecision)
        +TriggerDerelictionOfDutyArrest()
    }

    class TimeWaveManager {
        +CurrentWave GameWave
        +ClockInAndStartShift()
        +ConfirmClockOutAndEndShift()
    }

    class AIPartnerManager {
        +Instance AIPartnerManager
        +StartQuest(QuestDataSO, bool)
        +CompleteQuest(QuestDataSO)
        +NotifyVehicleDecision(VehicleDataSO, PlayerDecision)
    }

    class ResidentDatabase {
        +Instance ResidentDatabase
        -residentRegistry Dictionary~string_ResidentRecord~
        -enteredPlatesHistory HashSet~string~
        +TryGetResident(string) bool
        +IsDoppelganger(string) bool
    }

    class EndingManager {
        +ShowEnding(GameEndResult)
    }

    class GameSettingsManager {
        +Instance GameSettingsManager
        +SaveSettings()
    }

    class VehicleSpawner {
        -vehicleQueue Queue~VehicleDataSO~
        +CurrentVehicle VehicleController
        +WaitingBehindVehicle VehicleController
        +SpawnNextVehicle()
        +SpawnWaitingCarBehind()
    }

    class VehicleController {
        +VehicleData VehicleDataSO
        +CurrentState VehicleState
        +AllowPass(Transform)
        +DenyEntry(Transform, Transform, IReadOnlyList)
        +EliminateAndRemove()
    }

    class GateController {
        +AllowCurrentVehicle()
        +DenyCurrentVehicle()
    }

    class FirstPersonController {
        +CurrentInteractable IInteractable
        +SetGameplayInputEnabled(bool)
    }

    class EquipmentManager {
        -slots List~EquipmentSlot~
        +CurrentItem EquipmentItemBase
        +HeldDocument DocumentInteractable
        +ToggleOrEquipSlot(int)
        +UnequipCurrent()
    }

    class EquipmentItemBase {
        <<abstract>>
        +TryUse() bool
    }

    class DeskItemSpawner {
        +SpawnSideQuestDocument(DocumentDataSO) GameObject
        +ClearActiveSideQuestDocument(EquipmentManager)
    }

    class TrashBinInteractable {
        -trashStack Stack~DocumentDataSO~
    }

    class DialogueUI {
        +Instance DialogueUI
        -dialogueTree DialogueTree
        -visitedNodeIds HashSet~string~
        +StartDialogue(VehicleController, NPCDialogueInteractable)
    }

    class DialogueTree {
        +Root DialogueNode
        +BuildFromNPC(NPCDataSO, string) DialogueTree
    }

    class MainMenuUI {
        +Instance MainMenuUI
        +IsTitleActive bool
    }

    class VehicleDataSO {
        <<ScriptableObject>>
    }

    class NPCDataSO {
        <<ScriptableObject>>
    }

    class DocumentDataSO {
        <<ScriptableObject>>
    }

    class QuestDataSO {
        <<ScriptableObject>>
    }

    GameManager --> TimeWaveManager : subscribes wave and shift end
    GameManager --> ResidentDatabase : checks Doppelganger and records entry
    GameManager --> AIPartnerManager : notifies vehicle decisions
    EndingManager --> GameManager : listens OnGameEnded
    AIPartnerManager --> TimeWaveManager : triggers wave side quests
    AIPartnerManager --> DeskItemSpawner : spawns and clears intel docs
    AIPartnerManager --> VehicleSpawner : enqueues suspect vehicles
    AIPartnerManager o-- QuestDataSO : manages main and side quests

    VehicleSpawner *-- VehicleController : instantiates and queues
    VehicleSpawner o-- VehicleDataSO : FIFO Queue~VehicleDataSO~
    GateController --> VehicleSpawner : advances queue on clear
    GateController --> VehicleController : AllowPass or DenyEntry
    GateController --> GameManager : reports Allow or Deny

    VehicleDataSO --> NPCDataSO : contains occupant
    ResidentDatabase o-- DocumentDataSO : builds plate registry

    FirstPersonController --> IInteractable : raycasts and interacts
    FirstPersonController --> EquipmentManager : delegates left click
    EquipmentManager *-- EquipmentItemBase : manages 3 slots and empty hands
    EquipmentManager o-- DocumentInteractable : holds 3D document
    TrashBinInteractable ..|> IInteractable : implements
    TrashBinInteractable --> AIPartnerManager : reports trashed intel

    DialogueUI *-- DialogueTree : builds N-ary tree per driver
    DialogueTree --> NPCDataSO : reads multi-branch Q&A
    MainMenuUI --> FirstPersonController : locks or unlocks cursor
    MainMenuUI --> TimeWaveManager : starts 17:30 pre-shift
```

---

## 2. Data Layer & Enums (`NightStand.Data`)

ชั้นข้อมูลทั้งหมดสร้างด้วย `ScriptableObject`, `struct` และ `enum` เพื่อแยกข้อมูลเคสรถ บทสนทนาซักถาม เอกสาร และเควสต์ออกจากโค้ดตรรกะ

```mermaid
classDiagram
    direction LR

    class ScriptableObject {
        <<Unity>>
    }

    class VehicleDataSO {
        <<ScriptableObject>>
        -string frontLicensePlate
        -string rearLicensePlate
        -string vehicleModel
        -string vehicleColorName
        -Color vehicleColor
        -NPCDataSO npcData
        -bool isVehicleAnomaly
        -AnomalyCategory anomalyCategory
        -AnomalyDataSO vehicleAnomalyData
        +HasMatchingPlates bool
        +IsAnomalyVehicle bool
        +EffectiveStatus NPCStatus
        +EffectiveAnomalyData AnomalyDataSO
    }

    class NPCDataSO {
        <<ScriptableObject>>
        -string npcName
        -Sprite portrait
        -NPCStatus status
        -AnomalyDataSO anomalyData
        -string invalidReason
        -string houseNumber
        -string greetingDialogue
        -string identityResponse
        -List~DialogueFollowUpQA~ identityFollowUps
        -string purposeResponse
        -List~DialogueFollowUpQA~ purposeFollowUps
        -string alibiResponse
        -List~DialogueFollowUpQA~ alibiFollowUps
        -List~string~ suspiciousResponses
        -AudioClip suspiciousJumpscareClip
        +IsAnomaly bool
        +GetGreeting() string
        +GetIdentityResponse() string
        +GetPurposeResponse() string
        +GetAlibiResponse() string
        +GetSuspiciousResponse(int) string
    }

    class DialogueFollowUpQA {
        <<struct>>
        +string questionPrompt
        +string npcAnswer
    }

    class AnomalyDataSO {
        <<ScriptableObject>>
        -string anomalyId
        -string anomalyName
        -GameWave appearWave
        -string clueDescription
        -bool triggersJumpscare
        -AudioClip anomalySound
    }

    class DocumentDataSO {
        <<ScriptableObject>>
        -string documentTitle
        -DocumentType documentType
        -Sprite documentSprite
        -string bodyText
        -List~ResidentRecord~ residentRecords
        -string hiddenBackClueText
        -bool isSideQuestDocument
        -bool isFakeDocument
        -string linkedQuestId
        +GetFormattedContent() string
    }

    class ResidentRecord {
        <<struct>>
        +string residentName
        +string houseNumber
        +string licensePlate
        +string vehicleInfo
        +string profileNote
    }

    class QuestDataSO {
        <<ScriptableObject>>
        -string questId
        -string questTitle
        -QuestCategory category
        -GameWave triggerWave
        -string description
        -string partnerIntroMessage
        -string partnerCompleteMessage
        -DocumentDataSO questIntelDocument
        -VehicleDataSO suspectVehicleData
        -bool isFakeIntelQuest
        -int rewardDeskSpawnIndex
        -int rewardEquipmentSlotIndex
    }

    class ItemDataSO {
        <<ScriptableObject>>
        -string itemName
        -ItemType itemType
        -string description
        -Sprite icon
    }

    class GameWave {
        <<enumeration>>
        Wave1
        Wave2
        Wave3
    }

    class NPCStatus {
        <<enumeration>>
        Normal_Valid
        Normal_Invalid
        Anomaly
    }

    class PlayerDecision {
        <<enumeration>>
        Allow
        Deny
        Eliminate
    }

    class GameEndResult {
        <<enumeration>>
        None
        GoodEnding
        BadEnding_Infiltrated
        Arrested_InnocentKilled
        Arrested_DerelictionOfDuty
    }

    class AnomalyCategory {
        <<enumeration>>
        None
        NPC_Anomaly
        Vehicle_Anomaly
        Both
    }

    class DocumentType {
        <<enumeration>>
        ResidentList
        EntryPass
        RuleMemo
        QuestNote
    }

    class ItemType {
        <<enumeration>>
        Flashlight
        Key
        Eliminator
        Document
    }

    class QuestCategory {
        <<enumeration>>
        MainQuest
        SideQuest
    }

    VehicleDataSO --|> ScriptableObject
    NPCDataSO --|> ScriptableObject
    AnomalyDataSO --|> ScriptableObject
    DocumentDataSO --|> ScriptableObject
    QuestDataSO --|> ScriptableObject
    ItemDataSO --|> ScriptableObject

    VehicleDataSO --> NPCDataSO : npcData
    VehicleDataSO --> AnomalyDataSO : vehicleAnomalyData
    VehicleDataSO --> AnomalyCategory : anomalyCategory
    NPCDataSO *-- DialogueFollowUpQA : follow-up lists
    NPCDataSO --> AnomalyDataSO : anomalyData
    NPCDataSO --> NPCStatus : status
    DocumentDataSO *-- ResidentRecord : residentRecords
    DocumentDataSO --> DocumentType : documentType
    QuestDataSO --> DocumentDataSO : questIntelDocument
    QuestDataSO --> VehicleDataSO : suspectVehicleData
    QuestDataSO --> QuestCategory : category
    QuestDataSO --> GameWave : triggerWave
    AnomalyDataSO --> GameWave : appearWave
    ItemDataSO --> ItemType : itemType
```

---

## 3. Core Managers, Rules & Booth Systems (`NightStand.Core`)

ชั้นควบคุมกฎหลักของเกม นาฬิกากะทำงาน 9 นาที (`18:00–06:00`), ฐานข้อมูลลูกบ้าน (`Dictionary` + `HashSet`), เพื่อนร่วมงาน AI, การตั้งค่าเกม และฉากจบทั้ง 4 รูปแบบ

```mermaid
classDiagram
    direction TB

    class IInteractable {
        <<interface>>
        +InteractionPrompt string
        +Interact(GameObject interactor)
    }

    class ILockable {
        <<interface>>
        +IsLocked bool
        +TryUnlock() bool
    }

    class GameManager {
        +Instance GameManager
        +VehiclesAllowedCount int
        +VehiclesDeniedCount int
        +VehiclesEliminatedCount int
        +MistakeCount int
        +AnomaliesInfiltratedCount int
        +CurrentWave GameWave
        +EndResult GameEndResult
        +IsGameOver bool
        +OnStatsUpdated event
        +OnGameEnded event
        +ResetStats()
        +RegisterVehicleDecision(VehicleDataSO, PlayerDecision)
        +TriggerDerelictionOfDutyArrest()
        +ForceEndGame(GameEndResult)
    }

    class TimeWaveManager {
        +SkipTitleScreenOnce bool
        -float preShiftDurationSeconds
        -float shiftDurationSeconds
        +CurrentHour int
        +CurrentMinute int
        +CurrentWave GameWave
        +IsPreShift bool
        +IsWaitingForClockIn bool
        +IsWaitingForClockOut bool
        +HasClockedInForShift bool
        +HasShiftEnded bool
        +OnTimeUpdated event
        +OnWaveChanged event
        +OnClockInRequired event
        +OnShiftClockedIn event
        +OnClockOutRequired event
        +OnShiftEnded event
        +EnterPreShiftState()
        +ClockInAndStartShift()
        +ConfirmClockOutAndEndShift()
        +PauseTime()
        +ResumeTime()
    }

    class ResidentDatabase {
        +Instance ResidentDatabase
        -DocumentDataSO residentListDocument
        -Dictionary~string_ResidentRecord~ residentRegistry
        -HashSet~string~ enteredPlatesHistory
        +BuildDatabase()
        +TryGetResident(string, ResidentRecord) bool
        +IsRegisteredPlate(string) bool
        +IsDoppelganger(string) bool
        +RecordResidentEntry(string)
        +ResetShiftHistory()
    }

    class AIPartnerManager {
        +Instance AIPartnerManager
        -QuestDataSO mainQuest
        -List~QuestDataSO~ sideQuests
        -HashSet~string~ startedQuestIds
        -HashSet~string~ completedQuestIds
        +ActiveMainQuest QuestDataSO
        +ActiveSideQuest QuestDataSO
        +PendingTerminalQuest QuestDataSO
        +PendingReprintDocument DocumentDataSO
        +RealIntelTrashedCount int
        +NotifyEnteredPreShiftFromMenu()
        +StartQuest(QuestDataSO, bool)
        +CompleteQuest(QuestDataSO)
        +AcceptPendingQuestFromTerminal()
        +HandleSideQuestDocumentTrashed(DocumentDataSO)
        +AcknowledgeReprintWarningFromTerminal()
        +NotifyVehicleDecision(VehicleDataSO, PlayerDecision)
        +FailActiveSideQuest(string)
        +ShowSystemNotice(string)
    }

    class EndingManager {
        -GameManager gameManager
        -FirstPersonController playerController
        +ShowEnding(GameEndResult)
        +RestartShift()
        +ReturnToMainMenu()
    }

    class ShiftTerminalBox {
        +ClockState TerminalClockState
        +HasCompletedClockIn bool
        +Interact(GameObject)
        +RefreshWaypointVisibility()
    }

    class TerminalClockState {
        <<enumeration>>
        WaitingToInsertIDCard
        WaitingToRetrieveIDCard
        ClockedInReady
        WaitingToInsertClockOutCard
        WaitingToRetrieveClockOutCard
        ClockedOutComplete
    }

    class LockedTarget {
        -bool isLocked
        +IsLocked bool
        +OnUnlockedEvent UnityEvent
        +TryUnlock() bool
        +Interact(GameObject)
    }

    class QuestObjectiveTrigger {
        -QuestDataSO targetQuest
        +CompleteTargetQuest()
    }

    class GameSettingsManager {
        +Instance GameSettingsManager
        +MasterVolume float
        +BgmVolume float
        +SfxVolume float
        +MouseSensitivity float
        +InvertMouseY bool
        +FieldOfView float
        +CameraShakeEnabled bool
        +Brightness float
        +RegisterSfxSource(AudioSource)
        +ResetToDefaults()
    }

    class JumpscareManager {
        +Instance JumpscareManager
        -CameraShake cameraShake
        -float maxFlashAlpha
        +TriggerJumpscare(AudioClip, float, float)
    }

    class FlashlightJumpscareTarget {
        -GameWave minWave
        -float triggerProbability
    }

    class NightSkyboxController {
        +SetBrightnessMultiplier(float)
    }

    class StreetLampFlicker {
        +StreetLampBrightnessMultiplier float
        -Light targetLight
    }

    class WaypointBeaconEffect {
        -float bobAmplitude
        -float spinSpeed
    }

    ShiftTerminalBox ..|> IInteractable
    ShiftTerminalBox --> TerminalClockState
    ShiftTerminalBox --> TimeWaveManager : clocks in and out
    ShiftTerminalBox --> AIPartnerManager : prints or archives dispatches

    LockedTarget ..|> IInteractable
    LockedTarget ..|> ILockable
    LockedTarget --> QuestObjectiveTrigger : UnityEvent OnUnlocked
    QuestObjectiveTrigger --> AIPartnerManager : CompleteQuest

    GameManager --> TimeWaveManager
    GameManager --> ResidentDatabase
    GameManager --> AIPartnerManager
    EndingManager --> GameManager
    NightSkyboxController --> TimeWaveManager
    GameSettingsManager --> NightSkyboxController
    FlashlightJumpscareTarget --> JumpscareManager
```

---

## 4. Vehicle, Queue, Barrier Gate & Multi-Branch Dialogue (`NightStand.Vehicle` & `NightStand.Dialogue`)

ชั้นจัดการคิวรถเข้าด่าน (`Queue<VehicleDataSO>`), การขับเดินหน้า/ถอยหลัง 12 เมตรตีโค้งกลับรถ (Chaikin Curve), ระบบบีบแตรกดดันเมื่อรอนาน, ไม้กั้น 2.25 วินาที และต้นไม้บทสนทนาซักถามหลายระดับ (`N-ary DialogueTree`)

```mermaid
classDiagram
    direction TB

    class VehicleSpawner {
        -VehicleController vehiclePrefab
        -List~VehicleDataSO~ vehiclePool
        -Queue~VehicleDataSO~ vehicleQueue
        -HashSet~VehicleDataSO~ prioritySuspectSet
        +CurrentVehicle VehicleController
        +WaitingBehindVehicle VehicleController
        +QueuedCount int
        +EnqueueUpcomingVehicles(int)
        +SpawnNextVehicle()
        +SpawnWaitingCarBehind()
        +NotifyCurrentVehicleClearedGate(VehicleController)
        +EnqueueSuspectVehicle(VehicleDataSO)
        +AdminSpawnVehicleOfStatus(NPCStatus)
    }

    class VehicleController {
        -VehicleWaypoint~4~ waypoints
        -List~Vector3~ smoothTurnPath
        +VehicleData VehicleDataSO
        +CurrentState VehicleState
        +HasDriverHandedPass bool
        +HasReturnedPassToDriver bool
        +IsTrunkOpen bool
        +IsDriverAnnoyedFromWaiting bool
        +WasKeptWaitingInQueue bool
        +CanGateProcessDecision bool
        +OnArrivedAtGate event
        +OnClearedBarrierGate event
        +OnVehicleExited event
        +Initialize(VehicleDataSO, Transform, GameWave, bool)
        +AdvanceFromQueueToGate(Transform)
        +AllowPass(Transform)
        +DenyEntry(Transform, Transform, IReadOnlyList)
        +TakePassFromDriver()
        +ReturnPassToDriver()
        +MarkPlayerTalkedToDriver()
        +GetAnnoyedOpeningLine() string
        +OpenTrunk()
        +EliminateAndRemove()
    }

    class VehicleState {
        <<enumeration>>
        ApproachingQueue
        WaitingInQueue
        Approaching
        WaitingAtGate
        PassingThrough
        ReversingToTurn
        TurningBack
        Exited
    }

    class VehicleWaypoint {
        -VehicleWaypointType waypointType
        -GameWave unlockWave
        +UpdateVisibility(GameWave, bool)
        +Interact(GameObject)
    }

    class VehicleWaypointType {
        <<enumeration>>
        Front
        DriverWindow
        BackSeat
        Trunk
    }

    class GateController {
        -VehicleSpawner vehicleSpawner
        -float barrierTransitionDuration
        +IsBarrierFullyOpen bool
        +AllowCurrentVehicle()
        +DenyCurrentVehicle()
        +ToggleBarrierPin()
    }

    class GateButton {
        -GateButtonType buttonType
        -GateController gateController
        +Interact(GameObject)
    }

    class GateButtonType {
        <<enumeration>>
        Allow
        Deny
    }

    class NPCDialogueInteractable {
        -VehicleController vehicleController
        +SuspiciousPressCount int
        +Interact(GameObject)
        +IncrementSuspiciousPress() int
    }

    class DriverPassInteractable {
        -VehicleController vehicleController
        +Interact(GameObject)
    }

    class DialogueTree {
        +Root DialogueNode
        +BuildFromNPC(NPCDataSO, string) DialogueTree
    }

    class DialogueNode {
        +NodeId string
        +PromptLabel string
        +ResponseLine string
        +IsSuspicionEscalation bool
        +Parent DialogueNode
        +Children List~DialogueNode~
        +AddChild(DialogueNode) DialogueNode
        +GetChild(int) DialogueNode
    }

    VehicleSpawner *-- VehicleController : spawns active and waiting cars
    VehicleController --> VehicleState : CurrentState
    VehicleController *-- VehicleWaypoint : owns 4 inspection points
    VehicleWaypoint --> VehicleWaypointType
    GateButton --> GateButtonType
    GateButton --> GateController : triggers Allow or Deny
    GateController --> VehicleSpawner : NotifyCurrentVehicleClearedGate
    GateController --> VehicleController : AllowPass and DenyEntry

    NPCDialogueInteractable --> VehicleController : checks annoyed state
    DriverPassInteractable --> VehicleController : TakePassFromDriver
    DialogueTree *-- DialogueNode : N-ary hierarchy
    DialogueNode o-- DialogueNode : Parent and Children
```

---

## 5. Player, Equipment & Booth Items (`NightStand.Player`, `NightStand.Equipment`, `NightStand.Items`)

ชั้นควบคุมผู้เล่นมุมมองบุคคลที่หนึ่ง ระบบมือเปล่า (`Empty Hands`) / สลับอุปกรณ์ 3 ช่อง (`List<EquipmentSlot>`), โหมดหมุนตรวจวัตถุ 360 องศา, โต๊ะวางเอกสาร, ตู้เซฟรหัส 4 หลัก และถังขยะ (`Stack<DocumentDataSO>`)

```mermaid
classDiagram
    direction TB

    class FirstPersonController {
        -Transform playerCamera
        -EquipmentManager equipmentManager
        +CurrentInteractable IInteractable
        +IsCursorLocked bool
        +IsGameplayInputEnabled bool
        +OnHoverInteractableChanged event
        +SetGameplayInputEnabled(bool)
        +SetCursorLocked(bool)
        +SetSensitivityMultiplier(float, bool)
    }

    class CameraShake {
        +ShakeEnabled bool
        +Shake(float, float)
    }

    class EquipmentManager {
        -List~EquipmentSlot~ slots
        -bool startEmptyHanded
        +CurrentSlotIndex int
        +CurrentItem EquipmentItemBase
        +HeldDocument DocumentInteractable
        +HasEquippedItem bool
        +OnEquipmentChanged event
        +TryUseCurrentItem() bool
        +ToggleOrEquipSlot(int)
        +EquipSlot(int)
        +UnequipCurrent()
        +UnlockSlot(int, bool)
        +HoldDocument(DocumentInteractable)
        +ReturnHeldDocumentToDesk()
        +DiscardHeldSideQuestDocument()
    }

    class EquipmentSlot {
        +string slotLabel
        +EquipmentItemBase itemInstance
        +bool unlocked
    }

    class EquipmentItemBase {
        <<abstract>>
        #ItemDataSO itemData
        #EquipmentManager Manager
        +DisplayName string
        +OnEquip(EquipmentManager)
        +OnUnequip()
        +TryUse()* bool
    }

    class FlashlightItem {
        -Light spotLight
        +IsOn bool
        +TryUse() bool
        +SetLight(bool)
    }

    class KeyItem {
        -float useRange
        +TryUse() bool
    }

    class EliminatorItem {
        -float fireRange
        +TryUse() bool
    }

    class ItemInspectorController {
        +Is360Inspecting bool
        +IsFlourishing bool
        +TriggerFlourishInspect()
        +Enter360Inspect()
        +Exit360Inspect()
        +CancelFlourishIfActive()
    }

    class DeskItemSpawner {
        -List~DeskSpawnEntry~ spawnEntries
        -GameObject activeSideQuestDocInstance
        +SpawnAllInitialItems()
        +SpawnEntry(int) GameObject
        +SpawnSideQuestDocument(DocumentDataSO) GameObject
        +ClearActiveSideQuestDocument(EquipmentManager)
    }

    class DeskSpawnEntry {
        +string label
        +Transform spawnPoint
        +GameObject itemPrefab
        +DocumentDataSO overrideDocumentData
        +bool spawnOnStart
    }

    class DocumentInteractable {
        +ActiveDeskVehiclePass DocumentInteractable
        -DocumentDataSO documentData
        +IsSideQuestDocument bool
        +IsHeldInHand bool
        +AttachToHand(Transform)
        +ReturnToDeskSpot()
        +OpenOverlayView()
        +Interact(GameObject)
    }

    class TrashBinInteractable {
        -Stack~DocumentDataSO~ trashStack
        +TrashedCount int
        +PopLatestDocument() DocumentDataSO
        +ClearTrashStack()
        +Interact(GameObject)
    }

    class SafeBoxInteractable {
        -string correctPasscode
        +IsUnlocked bool
        +TryUnlockWithCode(string) bool
        +Interact(GameObject)
    }

    class EquipmentPickupInteractable {
        -int equipmentSlotIndex
        +Interact(GameObject)
    }

    FirstPersonController --> EquipmentManager : delegates item use
    EquipmentManager *-- EquipmentSlot : 3 slots
    EquipmentSlot o-- EquipmentItemBase : itemInstance
    FlashlightItem --|> EquipmentItemBase
    KeyItem --|> EquipmentItemBase
    EliminatorItem --|> EquipmentItemBase

    ItemInspectorController --> EquipmentManager : rotates active item or doc
    ItemInspectorController --> FirstPersonController : locks movement during 360 inspect

    KeyItem --> ILockable : unlocks cabinet or trunk
    EliminatorItem --> VehicleController : EliminateAndRemove
    EliminatorItem --> GameManager : RegisterVehicleDecision Eliminate

    DeskItemSpawner *-- DeskSpawnEntry
    DeskItemSpawner ..> DocumentInteractable : instantiates
    EquipmentManager o-- DocumentInteractable : HeldDocument
    TrashBinInteractable --> EquipmentManager : discards held doc
    TrashBinInteractable --> DeskItemSpawner : restores popped doc
    EquipmentPickupInteractable --> EquipmentManager : UnlockSlot
```

---

## 6. UI Layer & Procedural Editor Tools (`NightStand.UI` & `NightStand.Editor`)

ชั้นหน้าจอผู้ใช้งานทั้งหมด 11 คลาส (ตั้งแต่หน้าเมนูเริ่มเกม 3D สด, หน้าซักถาม 2x2, เครื่องอ่านเอกสาร, ตู้เซฟ, เมนูตั้งค่าเสียง/ภาพ ไปจนถึง Admin Panel ลับ `Shift + F1`) และเครื่องมือสร้างฉาก/เสียง/พื้นผิวอัตโนมัติใน Editor

```mermaid
classDiagram
    direction TB

    class MainMenuUI {
        +Instance MainMenuUI
        +IsTitleActive bool
        -EnterTitleScreenState()
        -TransitionToShiftRoutine()
    }

    class DialogueUI {
        +Instance DialogueUI
        -DialogueTree dialogueTree
        -DialogueNode currentNode
        -HashSet~string~ visitedNodeIds
        +IsOpen bool
        +StartDialogue(VehicleController, NPCDialogueInteractable)
        +ReturnToRootTopics()
        +CloseDialogue()
    }

    class DocumentViewerUI {
        +Instance DocumentViewerUI
        +IsOpen bool
        +OpenDocument(DocumentDataSO)
        +OpenCustomDocument(string, string, Sprite)
        +Close()
    }

    class SettingsMenuUI {
        +Instance SettingsMenuUI
        +IsOpen bool
        +OpenSettings()
        +CloseSettings()
    }

    class AIPartnerUI {
        +HideBannerImmediate()
        -RefreshQuestHUD()
    }

    class EquipmentSlotUI {
        -HandleEquipmentChanged(int, EquipmentItemBase)
    }

    class DigitalClockUI {
        -UpdateClockDisplay(int, int)
    }

    class CrosshairUI {
        -HandleHoverChanged(IInteractable)
    }

    class SafeKeypadUI {
        +Instance SafeKeypadUI
        +IsOpen bool
        +OpenForSafe(SafeBoxInteractable)
        +CloseKeypad()
    }

    class ScreenFaderUI {
        +Instance ScreenFaderUI
        +FadeOut(float) Coroutine
        +FadeIn(float) Coroutine
    }

    class AdminPanelUI {
        +IsOpen bool
        +SetOpen(bool)
    }

    class GreyboxSceneGenerator {
        <<static Editor>>
        +GenerateScene()
    }

    class GreyboxAudioSynthesizer {
        <<static Editor>>
        +GenerateAllAudioAssets(bool) GeneratedAudioPack
    }

    class GreyboxTextureSynthesizer {
        <<static Editor>>
        +GenerateAllTextures(bool) GeneratedTexturePack
    }

    MainMenuUI --> SettingsMenuUI : opens settings
    MainMenuUI --> ScreenFaderUI : fades into 17:30 shift
    MainMenuUI --> AIPartnerUI : hides banner on title

    DialogueUI --> DialogueTree : traverses branches
    DialogueUI --> VehicleController : TakePass and ReturnPass
    DocumentViewerUI --> DocumentDataSO : renders formatted text
    SafeKeypadUI --> SafeBoxInteractable : submits 4-digit PIN
    SettingsMenuUI --> GameSettingsManager : binds sliders and toggles
    AIPartnerUI --> AIPartnerManager : subscribes quest and radio events
    EquipmentSlotUI --> EquipmentManager : highlights slots or Empty Hands
    DigitalClockUI --> TimeWaveManager : displays 18:00 to 06:00
    CrosshairUI --> FirstPersonController : shows hover prompt

    GreyboxSceneGenerator ..> GreyboxAudioSynthesizer : synthesizes 17 WAV clips
    GreyboxSceneGenerator ..> GreyboxTextureSynthesizer : synthesizes PBR maps
```

---

## 7. สรุปโครงสร้างข้อมูลหลัก (Data Structures) และไฟล์สคริปต์ทั้งหมด

| โครงสร้างข้อมูล (Data Structure) | คลาสที่ใช้งาน | หน้าที่ในเกม | Time Complexity |
| :--- | :--- | :--- | :--- |
| **`Dictionary<string, ResidentRecord>`** | [ResidentDatabase.cs](file:///d:/Unity/262/Final262CDF/Assets/_Project/Scripts/Core/ResidentDatabase.cs) | ค้นหาข้อมูลลูกบ้านตามป้ายทะเบียนแบบ Hash Table | Lookup `O(1)` avg |
| **`HashSet<string>`** | [ResidentDatabase.cs](file:///d:/Unity/262/Final262CDF/Assets/_Project/Scripts/Core/ResidentDatabase.cs), [DialogueUI.cs](file:///d:/Unity/262/Final262CDF/Assets/_Project/Scripts/UI/DialogueUI.cs), [AIPartnerManager.cs](file:///d:/Unity/262/Final262CDF/Assets/_Project/Scripts/Core/AIPartnerManager.cs) | เช็กประวัติป้ายทะเบียนซ้ำ (จับ Doppelganger), เช็กหัวข้อคำถาม `[Asked]` และเช็กสถานะเควสต์ | Add / Contains `O(1)` avg |
| **`Queue<VehicleDataSO>`** | [VehicleSpawner.cs](file:///d:/Unity/262/Final262CDF/Assets/_Project/Scripts/Vehicle/VehicleSpawner.cs) | จัดคิวลำดับรถเข้าด่านตรวจแบบ FIFO | Enqueue / Dequeue `O(1)` |
| **`Stack<DocumentDataSO>`** | [TrashBinInteractable.cs](file:///d:/Unity/262/Final262CDF/Assets/_Project/Scripts/Items/TrashBinInteractable.cs) | ถังขยะเก็บเอกสารทิ้งล่าสุด 1 ชิ้นแบบ LIFO กู้คืนได้เฉพาะใบบนสุด | Push / Pop / Peek `O(1)` |
| **`N-ary Tree (DialogueTree / DialogueNode)`** | [DialogueTree.cs](file:///d:/Unity/262/Final262CDF/Assets/_Project/Scripts/Dialogue/DialogueTree.cs) | ต้นไม้บทสนทนาซักถามหลายแขนง + ลำดับคาดคั้นจับพิรุธ | Child Traversal `O(1)` |
| **`List<EquipmentSlot>` & `VehicleWaypoint[]`** | [EquipmentManager.cs](file:///d:/Unity/262/Final262CDF/Assets/_Project/Scripts/Equipment/EquipmentManager.cs), [VehicleController.cs](file:///d:/Unity/262/Final262CDF/Assets/_Project/Scripts/Vehicle/VehicleController.cs) | สลับช่องอุปกรณ์ `1–3` / มือเปล่า (`-1`) และจุดตรวจรอบรถ 4 จุด | Access `O(1)` |
