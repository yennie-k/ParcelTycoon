# 직원 정적 외형 통일 1-B

프로젝트 `C:/Unity/Projects/my/ParcelTycoon-UI`, 브랜치 `codex/ui-visual-pass-1`. 기준 커밋 `e9449aab2864cfb3efb7855dd6f61473875867f3` 유지.

플레이어의 기존 12개 기본 도형 디자인을 공통 시각 Prefab으로 복사하고, InputWorker와 DeliveryWorker에 연결했습니다. 입고는 기존 보라색, 출고는 기존 파란색 작업복입니다. 플레이어 디자인과 기존 시각 계층은 수정하지 않았습니다.

## 변경 파일

- `Assets/_Project/Scenes/MainScene.unity`: 두 직원의 자식 목록에 공통 Prefab 인스턴스 추가, 기존 캡슐 MeshRenderer만 off.
- `Assets/_Project/Prefabs/WorkerVisual.prefab` 및 `.meta`: 공통 시각 전용 Prefab 1개 신규.
- `Docs/UI/WorkerVisual-Pass-1B/`: 이 보고서, 전후 Game View·3인 정면 비교, 부품 및 역할색 수치·보존 검사·검증 로그·Editor 보조 코드.

게임 스크립트·기존 Material·플레이어·직원 물리/AI 설정 변경 없음. 신규 Material·Collider·Rigidbody·Trigger·Animator·런타임 스크립트 없음. 외부 에셋·EmojiOne 추가 없음. 걷기/팔·다리/운반/대기 및 벨트 애니메이션은 추가하지 않았습니다.

## 공통 구조 및 Hierarchy

```text
Player
└─ CharacterVisualRoot (기존 1-A 구조 그대로, Prefab 연결로 전환하지 않음)

Workers
├─ InputWorker (기존 Transform / CapsuleCollider / Rigidbody / InputWorkerAI 유지)
│  ├─ CarryPoint (기존 위치·부모 유지)
│  └─ CharacterVisualRoot (WorkerVisual.prefab 연결 인스턴스)
│     ├─ BootL / BootR          Cube
│     ├─ LegL / LegR            Cube
│     ├─ Coveralls              Capsule  ← 보라색 override
│     ├─ ArmL / ArmR            Capsule  ← 보라색 override
│     ├─ Head                   Sphere
│     ├─ HelmetDome             Sphere
│     ├─ HelmetBrim             Cylinder
│     └─ EyeL / EyeR            Sphere
└─ DeliveryWorker (기존 Transform / CapsuleCollider / WorkerAI 유지)
   ├─ CarryPoint (기존 위치·부모 유지)
   └─ CharacterVisualRoot (같은 Prefab 연결 인스턴스)
      └─ 위 12개 부품 동일, 몸통·양팔만 파란색 override
```

실제 연결 Prefab 인스턴스 2개를 사용합니다. 모든 부품의 local position/rotation/scale과 도형 Mesh는 플레이어 기준과 같습니다. 각 인스턴스의 local position/rotation은 0, Scale은 1입니다. 팔과 다리는 별도 자식으로 보존했습니다. 공통 Prefab의 기본 작업복은 원본 Player_Mat이고, 두 직원에서는 Coveralls/ArmL/ArmR 세 Renderer만 역할색을 override합니다.

플레이어는 기존 계층을 그대로 두므로 Prefab 제작/연결이 플레이어 디자인이나 원래 미커밋 작업을 바꾸지 않습니다.

## Material

| 부위 | 입고 직원 | 출고 직원 |
| --- | --- | --- |
| 몸통·양팔 | **InputWorker_Mat**: RGB (0.7268671,0.2516465,0.8207547), 약 #B940D1 | **DeliveryWorker_Mat**: RGB (0,0.54639816,1), 약 #008BFF |
| 머리 | 기존 WorkerSkin #F0CBA8 | 동일 |
| 안전모·챙 | 기존 SortingOutput #FFD46B | 동일 |
| 다리 | 기존 SortingFrame #526574 | 동일 |
| 신발·눈 | 기존 SortingBelt #293B46 | 동일 |

직원 색상 정체성과 기존 Material 속성을 그대로 재사용했습니다. 머리·안전모·팔·다리 비례와 전체 local 외형 크기 약 **1.02×1.97×0.76**은 플레이어와 같습니다. 발 local Y=-1이므로 기존 직원 높이 Y=1에서 바닥 Y=0에 닿습니다. [부품별 수치 및 역할색 override](parts.json)

## 기존 구조 및 물리 보존

직원 Scale=(1,1,1), CapsuleCollider radius=0.5 / height=2 / center=0 유지. 직원별 기존 위치·회전과 자식 CarryPoint도 유지했습니다. InputWorker의 기존 kinematic Rigidbody는 그대로이고, 원래 Rigidbody가 없는 DeliveryWorker에는 새로 추가하지 않았습니다.

CarryPoint는 두 직원 모두 기존 local `(0,1.8,-0.8)`, 상자 local 높이는 `i×1.05`입니다. 첫 상자 바닥 local Y=1.3과 안전모 최고 Y=0.97 사이 약 **0.33 간격**을 유지하며, 외형 때문에 운반점이나 상자를 옮기지 않았습니다.

기존 캡슐 Renderer는 제거하지 않고 enabled만 끄며 물리·AI 컴포넌트와 원래 Renderer 참조/Material은 남깁니다. 기존 직원의 이동 속도 3, 회전 처리, pickupInterval 0.3, CollectionDuration 1.5 및 기본 운반량/업그레이드 직렬화 값은 바이트 단위 동일합니다.

## 실제 Play Mode 검증

Unity 6000.3.10f1에서 `Library/HUDAudit/Project` 격리 복제본으로 실행했습니다. 실제 사용자 저장 대신 `Library/WorkerVisualAudit/test-save`를 사용했습니다.

- 고용 전 두 직원의 activeSelf=false와 시각 계층 비표시 확인.
- **기존 해금 순서**인 두 번째 입고(300) → 출고 직원(500) → 입고 직원(1000)을 따라 기존 PurchaseZone.OnTriggerEnter 결제 경로로 고용했습니다. 테스트에서 재화를 지급하고 콜백을 호출했으며, 원래 결제 코루틴과 target 활성화/저장을 실행했습니다. 고용 가격·조건 자체는 수정하지 않았습니다.
- 고용 후 인스턴스당 Renderer 12개, 플레이어와 부품 Transform 일치, 작업복 역할색, 캡슐 Renderer off, 새 물리 컴포넌트 0 검사 통과.
- 1/2/3개 각 용량에서 실제 AI가 테스트 상자를 **자동 탐색·접근·픽업·운반**했습니다. 입고 Trigger 전달 1/2/3개, 출고 보상 +100/+200/+300 및 CarryCount=0 확인.
- 각 운반량에서 부모/간격/소유권과 모든 새 부품의 Renderer bounds를 검사했습니다. **두 직원 모두 신체와 상자 부피 교차 0**. 테스트에서만 공개 SetMaxCarryCount로 1~3을 적용했으며 원본 기본 용량/업그레이드 조건은 그대로입니다.
- 마지막에는 기존 SortingStation/컨베이어 상자 애니메이션과 두 AI를 동시에 켜고, 플레이어를 원래 FixedUpdate/Rigidbody 경로로 움직였습니다. 두 직원·플레이어·CameraFollow 모두 이동하는 것을 확인했습니다. 물리 키보드 수동 조작 검사는 아닙니다.
- 1920×1080과 960×540 각각에서 고용 전후, 직원별 1~3개 운반, 완료 및 동시 작업을 실제 Camera.Render로 캡처했습니다.
- 정면 3인 사진은 비교용 임시 카메라/위치·레이어를 사용하고 즉시 복원했습니다. 실제 Scene의 캐릭터 위치·레이어와 Main Camera/CameraFollow 설정은 보존했습니다.
- 캡처용 테스트 Canvas만 ScreenSpaceCamera로 전환했습니다. 원본 HUD/UI는 수정하지 않았습니다. 고용 중 HUD는 실제 프레임의 결제·진행 상태를 표시하므로 고용 직후와 다음 프레임의 표시에는 차이가 있을 수 있습니다.

높은 운반 스택은 기존 카메라 투영에서 HUD와 일부 겹칠 수 있습니다. 캐릭터가 표지판 바로 앞에 서면 표지판이 일시적으로 가려지는 기존 특성도 보존했습니다. 모든 임의의 경로에서 화면상 가림이 없다는 검사는 아닙니다.

## 회귀 및 보존 결과

- 기존 물류·입출고 적재·확장·UI/구매 패드·Goal 검사 통과.
- ParcelBalanceRegressionChecks: **PASS 99 / FAIL 0**.
- WorkerCarryPlayModeValidation: 실제 픽업 간격, 두 직원 1/2/3개 운반, 포화 대기·전달·부분 결제·출고 보상 통과.
- **Save v3 JSON roundtrip 및 완료/부분 결제 복원 통과**.
- 작업 시작 시점의 기존 파일 **618개 SHA-256 동일**. 플레이어 외형 및 기존 미추적 검증 원본 334개를 포함한 이전 자료 보존.
- 기존 씬 블록은 직원 Transform 자식 목록 2개와 캡슐 MeshRenderer enabled 2개, **총 4개만 변경**. 기존 직원 Transform의 위치/회전/Scale과 물리/AI 설정 및 플레이어·UI·시설의 다른 블록 모두 바이트 단위 동일.
- 씬의 신규 블록 4개는 연결 PrefabInstance 2개와 stripped root Transform 2개입니다. Prefab은 GameObject/Transform/MeshFilter/MeshRenderer만 포함합니다.
- `git diff --check` 통과. HEAD e9449aab 유지, 스테이징·Commit/Push 및 이력 변경 없음. 기존 ParcelTycoon 백업 폴더 수정 없음.

[검증 로그](validation-results.txt) · [보존 검사](preservation-check.json) · [작업 전 Git 상태](git-before.txt)

## 정면 색상·비례 비교

정면 카메라 기준 **왼쪽 출고(파랑) / 가운데 플레이어(주황) / 오른쪽 입고(보라)**.

![세 캐릭터 정면 비교](after-team-front-1200.png)

[기존 캡슐 직원과 플레이어](before-team-front-1200.png)

## 실제 Game View 전후

같은 테스트 절차를 재실행했으며 이동/픽업 시점과 카메라 추적에는 소폭 차이가 있습니다.

| 상태 | 이전 1920×1080 | 이후 1920×1080 | 이전 960×540 | 이후 960×540 |
| --- | --- | --- | --- | --- |
| 고용 전 | [보기](before-before-hire-1920.png) | [보기](after-before-hire-1920.png) | [보기](before-before-hire-960.png) | [보기](after-before-hire-960.png) |
| 고용 후 | [보기](before-hired-1920.png) | [보기](after-hired-1920.png) | [보기](before-hired-960.png) | [보기](after-hired-960.png) |
| 입고 1개 자동 운반 | [보기](before-input-carry-1-1920.png) | [보기](after-input-carry-1-1920.png) | [보기](before-input-carry-1-960.png) | [보기](after-input-carry-1-960.png) |
| 출고 1개 자동 운반 | [보기](before-output-carry-1-1920.png) | [보기](after-output-carry-1-1920.png) | [보기](before-output-carry-1-960.png) | [보기](after-output-carry-1-960.png) |
| 입고 2개 자동 운반 | [보기](before-input-carry-2-1920.png) | [보기](after-input-carry-2-1920.png) | [보기](before-input-carry-2-960.png) | [보기](after-input-carry-2-960.png) |
| 출고 2개 자동 운반 | [보기](before-output-carry-2-1920.png) | [보기](after-output-carry-2-1920.png) | [보기](before-output-carry-2-960.png) | [보기](after-output-carry-2-960.png) |
| 입고 3개 자동 운반 | [보기](before-input-carry-3-1920.png) | [보기](after-input-carry-3-1920.png) | [보기](before-input-carry-3-960.png) | [보기](after-input-carry-3-960.png) |
| 출고 3개 자동 운반 | [보기](before-output-carry-3-1920.png) | [보기](after-output-carry-3-1920.png) | [보기](before-output-carry-3-960.png) | [보기](after-output-carry-3-960.png) |
| 3개 전달·출고 완료 | [보기](before-completed-3-1920.png) | [보기](after-completed-3-1920.png) | [보기](before-completed-3-960.png) | [보기](after-completed-3-960.png) |
| 플레이어·직원 동시 작업 | [보기](before-concurrent-1920.png) | [보기](after-concurrent-1920.png) | [보기](before-concurrent-960.png) | [보기](after-concurrent-960.png) |
