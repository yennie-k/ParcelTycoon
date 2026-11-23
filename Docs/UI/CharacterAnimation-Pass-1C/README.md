# 공통 걷기·정지 시각 애니메이션 1-C

프로젝트 `C:/Unity/Projects/my/ParcelTycoon-UI`, 브랜치 `codex/ui-visual-pass-1`, 기준 HEAD `e9449aab2864cfb3efb7855dd6f61473875867f3` 유지.

플레이어와 두 직원에 동일한 CharacterWalkVisual 컴포넌트를 적용했습니다. 기존 기본 도형·재질·정지 자세를 유지하고 어깨·엉덩이 Pivot만 움직입니다. 이동·AI·물리·운반·분류·UI·카메라·저장 코드는 수정하지 않았습니다.

## 변경 파일

- `Assets/_Project/Scripts/Player/CharacterWalkVisual.cs` 및 `.meta`: 세 캐릭터 공통 시각 전용 컴포넌트.
- `Assets/_Project/Scenes/MainScene.unity`: 플레이어 CharacterVisualRoot에 컴포넌트와 비충돌 Pivot 4개 추가, 기존 팔/다리/신발을 Pivot 아래로 옮김.
- `Assets/_Project/Prefabs/WorkerVisual.prefab`: 같은 구성 적용. 기존 직원 2개 인스턴스는 공통 Prefab에서 상속하며 작업복 색상 override는 유지.
- `Docs/UI/CharacterAnimation-Pass-1C/`: 실제 Play 화면, 확대 위상 비교, 구조·보존 검사, 검증 로그 및 검증용 Editor 소스.

새 Material/모델/텍스처/아이콘/폰트/EmojiOne 없음. Collider/Rigidbody/Trigger/Animator 추가 없음. 벨트 회전·파티클·상자 들기 자세·방향 제어는 추가하지 않았습니다.

## 구현 구조

```text
Player / InputWorker / DeliveryWorker (기존 이동·물리·CarryPoint 그대로)
├─ CarryPoint (걷기 Pivot 밖, 기존 위치·부모 보존)
└─ CharacterVisualRoot + CharacterWalkVisual
   ├─ Coveralls / Head / HelmetDome / HelmetBrim / EyeL / EyeR (정적)
   ├─ ShoulderPivotL → ArmL
   ├─ ShoulderPivotR → ArmR
   ├─ HipPivotL → LegL / BootL
   └─ HipPivotR → LegR / BootR
```

| Pivot | root 기준 local 위치 | 부품 rest offset |
| --- | --- | --- |
| ShoulderPivotL/R | (±0.42,0.11,0.03) | Arm (0,-0.26,0) |
| HipPivotL/R | (±0.18,-0.41,0) | Leg (0,-0.19,0), Boot (±0.02,-0.47,0.06) |

새 부모를 추가할 때 기존 부품의 rest 위치·회전·크기를 유지했습니다. 원본과 새 계층에서 팔/다리/신발 위치를 합산해 0.00001 이내 일치를 검사했습니다. 기존 메시·재질·Renderer 식별자는 보존해 직원 색상 override도 정상 유지됩니다.

이 컴포넌트는 locomotion Pivot의 local X 회전과 Hip의 작은 Y lift만 소유합니다. 향후 운반 자세는 이 Pivot 아래의 별도 Pose 자식에 적용할 수 있어 같은 Transform을 두 애니메이션이 덮어쓰지 않도록 확장할 수 있습니다. 이번에는 해당 자세 계층/동작을 구현하지 않았습니다.

## 실제 이동 판정과 속도

- LateUpdate, 실행 순서 200에서 **부모 캐릭터 Root의 실제 월드 위치 변화량**을 읽습니다. 플레이어는 Rigidbody 이동/보간 결과, 직원은 원래 AI MoveTowards 결과를 관찰합니다.
- Y 변화를 제외한 수평 거리 / Time.deltaTime으로 속도를 계산합니다. 입력값·AI 열거 상태·Rigidbody 속도값 자체는 이동 판정에 쓰지 않습니다.
- 임계값 **0.08 world units/s** 미만은 걷지 않습니다. 서 있기·제자리 회전·미세 떨림·입력만 있고 충돌로 막힌 상태는 발을 흔들지 않습니다.
- 위상은 이동 거리 / **2.2 units per cycle** × 2π만큼 진행합니다. 정상 플레이어 5 units/s는 약 2.27 cycle/s, 직원 3 units/s는 약 1.36 cycle/s이며 실제 속도가 달라지면 주기도 비례합니다. 이동 속도 자체를 쓰거나 변경하지 않습니다.
- 1프레임 이동이 max(1 unit, 12 units/s × dt)를 넘으면 배치/텔레포트로 보고 자세·위상을 초기화합니다.

## 팔·다리, 정지 및 운반

- **왼팔 + 오른다리 / 오른팔 + 왼다리**가 같은 방향으로 움직이며, 양쪽은 반대 위상입니다.
- 다리: local X **±22°**, 팔: **±12°**. 속도가 1.5보다 낮을 때는 진폭을 낮춥니다.
- 이동 시작/정지 weight는 초당 8의 MoveTowards로 보간합니다. 정지 시 위상은 진행하지 않고 weight만 0으로 내려 **최대 약 0.125초 + 프레임 단위**에 기본 자세로 복귀합니다. 정지 후 계속 흔들리는 별도 idle oscillator는 없습니다.
- 각진 신발의 앞끝이 바닥을 파고들지 않도록 Hip Y에 `0.26 × abs(sin(다리각도))`만큼 시각 lift를 더합니다. 최대 약 0.0974 unit이며 몸통·머리·CharacterVisualRoot 및 물리 Root는 올리지 않습니다.
- 기존 HasBox를 읽어 **운반 중 팔 진폭만 20%, 최대 ±2.4°**로 줄입니다. 다리는 그대로 걷습니다. 상자 들기 자세를 새로 만들지 않으며 상자 Transform·CarryPoint·부모/간격은 변경하지 않습니다.
- Time.deltaTime=0이면 pose/위상도 그대로 멈춥니다. 일시정지 중 unscaled clock을 사용하지 않습니다.
- 컴포넌트/오브젝트 비활성화 시 Pivot을 기본 자세로 복원하고, 활성화 시 현재 Root 위치에서 다시 이동을 관찰합니다. Save v3에 애니메이션 상태를 추가하지 않습니다.

## 실제 Play Mode 검증 결과

Unity **6000.3.10f1**의 프로젝트 내부 `Library/HUDAudit/Project` 격리 복제본에서 실제 Play Mode로 실행했습니다. 사용자 저장 대신 `Library/WalkAudit/test-save`를 사용했습니다.

| 대상/항목 | 결과 |
| --- | --- |
| 빈손 플레이어 보행 | 교차 위상·좌우 역상 통과. 실제 다리 peak 약 **21.998°**, 팔 상한 12° |
| 플레이어 정지 | 0.3초 후 모든 Pivot 각도 0, 이후 위상 변화 없음 |
| 키보드 방향 전환 | 기존 ReadKeyboardInput 경로에 가상 S/A/UpArrow/RightArrow 입력 주입. 실제 Rigidbody 이동·회전·CameraFollow 통과 |
| 입력만 있고 이동 불가 | 테스트에서 Rigidbody 위치를 고정하고 입력 유지. 걷기 없음 |
| 미세 이동 | 0.02 units/s의 작은 변화에서 기본 자세 유지 |
| 텔레포트 | 큰 배치 이동을 빠른 보행으로 오인하지 않음 |
| 일시정지/재개 | timeScale=0 동안 Pivot 회전 불변, 재개 후 정상 |
| 플레이어 3개 운반 보행 | 팔 peak 약 **2.3999°**, 다리 약 **21.999°**, 신체/상자 부피 교차 없음 |
| 플레이어 4개 운반 보행 | 팔 peak 약 **2.3994°**, 다리 약 **21.994°**, 교차 없음 |
| 플레이어 5개 운반 보행 | 팔 peak 약 **2.3997°**, 다리 약 **21.997°**, 교차 없음 |
| 입고 직원 자동 운반 1/2/3 | 실제 AI 탐색·픽업·이동·Trigger 전달 완료, 다리 peak **22°**, 운반 중 팔 상한 2.4° |
| 출고 직원 자동 운반 1/2/3 | 실제 AI 픽업·이동·출고 완료 및 +100/+200/+300, 다리 peak **22°** |
| 두 직원 도착 정지 | 각 전달 완료 후 기본 자세 복귀 검사 통과 |
| 세 캐릭터 동시 작업 | 실제 AI 2명과 기존 플레이어 이동/CameraFollow 및 컨베이어 동작 확인 |
| 신발 바닥 | 매 검사 프레임 Renderer bounds.min.y ≥ -0.02, 바닥 관통 방지 |
| 비활성화 | 시각 자세 복원, 기존 캐릭터/물리 객체 유지 |

플레이어의 키 입력 검사는 테스트용 가상 Keyboard와 Input System 이벤트를 사용했습니다. 동시 작업은 기존 FixedUpdate에 입력을 주입했습니다. 수동 키보드 전수 플레이 검사는 아닙니다. 직원 운반량 1~3은 테스트 중 공개 용량 API로 구성했고 개발 씬의 기본 용량·가격·조건은 그대로입니다.

Game View는 원래 CameraFollow가 켜진 상태에서 **1920×1080 / 960×540**으로 캡처했습니다. 테스트 Canvas만 ScreenSpaceCamera로 바꿔 HUD를 포함했으며 원본 Camera/Canvas는 보존했습니다. 보행 위상별로 다리와 팔이 앞뒤로 교차하고, 정지 후 기존 작업자 실루엣으로 돌아오는 것을 확인했습니다. 높은 상자 스택의 HUD 가림이나 인물이 표지판 바로 앞에 섰을 때의 일시 가림은 기존과 같이 남을 수 있습니다.

## 회귀 및 보존

- 기존 이동/운반/입출고 전달과 출고 +100 확인.
- ProgressionTestWindow.RunBatch: 기존 입력 1~10, 출력 두 열, 확장 5→10, UI·Goal·구매 패드 검사 통과.
- ParcelBalanceRegressionChecks: **PASS 99 / FAIL 0**.
- WorkerCarryPlayModeValidation: 픽업 간격·양 직원 1/2/3개 운반·포화 대기·부분 결제·출고 보상 통과.
- **Save v3 JSON roundtrip 및 완료/부분 결제 복원 통과**.
- 컨베이어 별도 Play 회귀: Lv.1~4 시간, 도중 업그레이드, pause/resume, 비활성화, 연속/포화, 상자 제거와 다음 코루틴 소유권, 동시 작업 모두 통과.
- 기존 파일 **676개 SHA-256 동일**. 기존 미추적 검증 원본 334개와 1-A/1-B 자료는 삭제·수정·스테이징하지 않았습니다.
- Scene과 WorkerVisual.prefab에서 기존 변경 블록은 시각 Root GO/Transform 및 팔·다리·신발 Transform 각 8개, 신규 9블록은 Pivot GO/Transform 4쌍 + 공통 MonoBehaviour입니다. 기존 캐릭터 Root/물리/CarryPoint/AI/입력/시설/UI·Material 블록은 그대로입니다.
- rest 모양·비율 보존 검사 통과. 신규 비충돌 부모만 추가하고 기존 도형 12개를 재사용했습니다.
- `git diff --check` 통과. HEAD/브랜치 유지, 스테이징·Commit/Push 및 이력 변경 없음.

[검증 로그](validation-results.txt) · [보존 결과](preservation-check.json) · [계층 변경](structure-changes.json) · [정지 외형 보존](rest-shape-check.json) · [작업 전 Git 상태](git-before.txt)

## 보행 위상 확대 비교

실제 1920 Play 화면의 서로 반대 위상 두 장을 잘라 4배 확대했습니다. 원본 프레임의 팔·다리와 발 위치 차이를 보여주며 새로운 이미지를 합성한 것이 아닙니다.

![보행 위상 A와 B](walk-phase-detail.png)

## 플레이어 원본 Game View

| 상태 | 1920×1080 | 960×540 |
| --- | --- | --- |
| 빈손 보행 위상 A | [1920](walk-positive-1920.png) | [960](walk-positive-960.png) |
| 빈손 보행 위상 B | [1920](walk-negative-1920.png) | [960](walk-negative-960.png) |
| 정지 복귀 | [1920](stopped-1920.png) | [960](stopped-960.png) |
| 3개 운반 중 걷기 | [1920](walking-carry-3-1920.png) | [960](walking-carry-3-960.png) |
| 4개 운반 중 걷기 | [1920](walking-carry-4-1920.png) | [960](walking-carry-4-960.png) |
| 5개 운반 중 걷기 | [1920](walking-carry-5-1920.png) | [960](walking-carry-5-960.png) |

[정지·미운반](Player/after-rest-960.png) · [기존 정적 외형 참고](reference-static-player-960.png)

## 직원 및 동시 작업 원본 Game View

| 상태 | 1920×1080 | 960×540 |
| --- | --- | --- |
| 입고 1개 | [1920](Workers/after-input-carry-1-1920.png) | [960](Workers/after-input-carry-1-960.png) |
| 출고 1개 | [1920](Workers/after-output-carry-1-1920.png) | [960](Workers/after-output-carry-1-960.png) |
| 입고 2개 | [1920](Workers/after-input-carry-2-1920.png) | [960](Workers/after-input-carry-2-960.png) |
| 출고 2개 | [1920](Workers/after-output-carry-2-1920.png) | [960](Workers/after-output-carry-2-960.png) |
| 입고 3개 | [1920](Workers/after-input-carry-3-1920.png) | [960](Workers/after-input-carry-3-960.png) |
| 출고 3개 | [1920](Workers/after-output-carry-3-1920.png) | [960](Workers/after-output-carry-3-960.png) |
| 양쪽 전달 후 정지 | [1920](Workers/after-completed-3-1920.png) | [960](Workers/after-completed-3-960.png) |
| 세 캐릭터 동시 작업 | [1920](Workers/after-concurrent-1920.png) | [960](Workers/after-concurrent-960.png) |

[기존 정적 직원 동시 작업 참고](reference-static-workers-960.png). 정적 참고 이미지는 이전 실제 검증 캡처의 읽기 전용 사본으로, 원본 파일을 수정하지 않았습니다. 캐릭터 위치와 카메라 추적 시점은 현재 보행 캡처와 다를 수 있습니다.

검증 소스는 Validation 아래에 보관했고, 런타임 게임 경로에 포함한 테스트 컴포넌트는 없습니다. 컨베이어 회귀의 추가 캡처는 ConveyorRegression에 분리했습니다.
