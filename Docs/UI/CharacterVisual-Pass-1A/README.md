# 플레이어 정적 로우폴리 외형 1-A

프로젝트 `C:/Unity/Projects/my/ParcelTycoon-UI` / 브랜치 `codex/ui-visual-pass-1`  
기준 커밋 `e9449aab2864cfb3efb7855dd6f61473875867f3` 유지.

플레이어 1명에만 노란 안전모·둥근 머리·주황색 작업복·짧은 팔다리를 가진 장난감 작업자 외형을 적용했습니다. Unity 기본 도형 12개를 사용했으며 애니메이션이나 새로운 이동 제어는 없습니다. 입고·출고 직원은 수정하지 않았습니다.

## 변경 파일

- `Assets/_Project/Scenes/MainScene.unity`: Player 자식 CharacterVisualRoot 및 기본 도형 12개. 기존 Player MeshRenderer만 off.
- `Assets/_Project/Materials/PlayerVisual.meta`
- `Assets/_Project/Materials/PlayerVisual/WorkerSkin.mat` 및 `.meta`: 단색 URP/Lit 피부 재질 1개.
- `Docs/UI/CharacterVisual-Pass-1A/`: 본 보고서, 전후 Game/정면/측면 캡처, 초기 후보, 부품 JSON·검증 로그·보존 결과 및 검증 보조 코드.

**원본 게임 스크립트·Prefab·기존 Material 수정 없음.** Collider·Rigidbody·Animator·Trigger 및 런타임 스크립트 신규 추가 없음. 외부 리소스·폰트·EmojiOne 없음. Commit/Push 및 이력 변경 없음. 기존 백업 프로젝트와 보존 중인 미추적 검증 원본을 삭제·수정하거나 스테이징하지 않았습니다.

## 기존 구조 조사 및 보존

Player world position `(0,1,0.5)`, rotation `(0,0,0)`, Scale `(1,1,1)`을 보존했습니다. 기존 CapsuleCollider는 radius=0.5 / height=2 / center=(0,0,0), Rigidbody mass=1, gravity 및 constraints 등 모든 직렬화 값이 동일합니다.

PlayerMovement는 기존 ReadKeyboardInput/joystick에서 방향을 읽어 Rigidbody.linearVelocity를 설정하고, Quaternion.LookRotation/Slerp 및 MoveRotation으로 +Z 전방을 이동 방향에 맞춥니다. 모델의 얼굴도 **로컬 +Z 전방**으로 만들었습니다. Scene 기본 방향은 카메라에서 등을 보는 방향이며, S로 이동하면 카메라 쪽을 향합니다. 카메라는 원래 CameraFollow가 같은 Player를 추적합니다.

PlayerCarry의 CarryPoint는 Player의 기존 자식, local `(0,1.8,-0.8)`, rotation=0, scale=1입니다. 상자는 이 CarryPoint의 자식으로 기존 local `(0,i*1.05,0)`에 적재됩니다. 원래 pickupInterval=0.3, Lv.1/2/3 용량 3/4/5 유지. 모델을 맞추기 위해 운반점·상자 크기·적재 간격을 옮기지 않았습니다.

게임 스크립트에서 Player의 Renderer를 색상 변경/물류 동작에 사용하는 참조는 없음을 확인했습니다. 기존 Renderer는 제거하지 않고 enabled만 끄고, MeshFilter·Collider·Rigidbody·CarryPoint 및 게임 컴포넌트는 유지했습니다. 기존 Editor 검증에서 사용하는 Renderer.bounds도 계속 존재합니다.

## Hierarchy

```text
Player (기존 물리 및 게임 컴포넌트, MeshRenderer만 off)
├─ CarryPoint (기존 위치/부모 유지)
└─ CharacterVisualRoot (local position/rotation 0, scale 1)
   ├─ BootL / BootR         Cube
   ├─ LegL / LegR           Cube
   ├─ Coveralls             Capsule
   ├─ ArmL / ArmR           Capsule
   ├─ Head                  Sphere
   ├─ HelmetDome            Sphere
   ├─ HelmetBrim            Cylinder
   └─ EyeL / EyeR           Sphere
```

팔·다리는 독립 오브젝트이며 이후 애니메이션을 붙일 수 있습니다. 이번에는 정적 도형으로만 구성했습니다.

## 부품 위치·크기·Material

모든 위치와 Scale은 CharacterVisualRoot 기준 local, 부품 회전은 모두 0입니다. Sphere/Cube의 Scale은 실제 크기이며, Capsule과 Cylinder는 기본 높이가 2이므로 실제 Y 크기는 Scale.y ×2입니다.

| 부품 | 중심 local (X,Y,Z) | localScale (X,Y,Z) | Material |
| --- | --- | --- | --- |
| Coveralls | (0.0, -0.12, 0.0) | (0.7, 0.34, 0.46) | Player_Mat |
| BootR | (0.2, -0.88, 0.06) | (0.3, 0.24, 0.5) | SortingBelt |
| ArmL | (-0.42, -0.15, 0.03) | (0.18, 0.26, 0.2) | Player_Mat |
| Head | (0.0, 0.51, 0.025) | (0.62, 0.62, 0.56) | WorkerSkin |
| EyeR | (0.12, 0.53, 0.302) | (0.065, 0.085, 0.035) | SortingBelt |
| ArmR | (0.42, -0.15, 0.03) | (0.18, 0.26, 0.2) | Player_Mat |
| HelmetBrim | (0.0, 0.68, 0.06) | (0.78, 0.025, 0.76) | SortingOutput |
| EyeL | (-0.12, 0.53, 0.302) | (0.065, 0.085, 0.035) | SortingBelt |
| LegR | (0.18, -0.6, 0.0) | (0.24, 0.38, 0.28) | SortingFrame |
| BootL | (-0.2, -0.88, 0.06) | (0.3, 0.24, 0.5) | SortingBelt |
| HelmetDome | (0.0, 0.78, 0.015) | (0.7, 0.38, 0.64) | SortingOutput |
| LegL | (-0.18, -0.6, 0.0) | (0.24, 0.38, 0.28) | SortingFrame |

Boot 실제 크기 `(0.30,0.24,0.50)`, Leg `(0.24,0.38,0.28)`, Coveralls `(0.70,0.68,0.46)`, Arm `(0.18,0.52,0.20)`, Head `(0.62,0.62,0.56)`, HelmetDome `(0.70,0.38,0.64)`, HelmetBrim `(0.78,0.05,0.76)`입니다.

| Material | 색상 및 속성 | 적용 |
| --- | --- | --- |
| Player_Mat | 기존 RGB (1,0.4609573,0), Smoothness 0.5 그대로 | 몸통·팔 |
| SortingFrame | 기존 #526574 | 바지 다리 |
| SortingBelt | 기존 #293B46 | 신발·눈 |
| SortingOutput | 기존 #FFD46B | 안전모·챙 |
| WorkerSkin (신규) | #F0CBA8, Metallic 0, Smoothness 0.22 | 머리 |

기존 물류 시설 재질과 원래 플레이어 주황색을 재사용했습니다. 새 피부 재질은 외부 텍스처 없이 URP/Lit 단색입니다.

## 캡슐과 외형 크기 비교

실제 Play Mode의 모든 새 Renderer.bounds를 합산했습니다.

| 항목 | 기존 캡슐 | 새 외형 |
| --- | --- | --- |
| 전체 크기 X×Y×Z | 1.00×2.00×1.00 | **1.02×1.97×0.76** |
| world Y 범위 (정지) | 0~2 | **0~1.97** |
| 중심 위치 (정지) | (0,1,0.5) | (0,0.985,0.56) |

양팔 끝만 X 방향에서 반지름 경계를 약 0.01씩 넘으며, 높이·깊이는 기존 범위 안입니다. 발바닥 local Y=-1로 기존 캡슐 바닥과 일치합니다. Collision은 기존 캡슐 하나만 사용하므로 새 장식이 접근이나 이동 경로를 막지 않습니다.

## 상자 3·4·5개 운반

실제 기존 PlayerCarry.OnTriggerStay 획득 경로를 테스트에서 호출하고, 실제 픽업 간격을 기다리며 각각 3·4·5개를 채웠습니다. 부모·수량·용량·각 local 높이를 검사했습니다.

- 세 상태 모두 **상자 Renderer bounds와 머리·안전모·팔·몸통 등 12개 부품의 부피 교차 0**.
- 첫 상자의 바닥은 Player local Y=1.3, 새 안전모 최상단은 0.97이므로 세로 여유 약 **0.33**. 기존 캡슐에서는 이 간격이 0.30이었습니다.
- 기존처럼 상자는 뒤쪽 위에 쌓입니다. 높은 4·5개 스택의 상단은 Game View에서 Goal HUD에 가려질 수 있습니다. 카메라·HUD·운반점 및 상자 간격을 보존한 결과이며 이 작업에서 새 배치로 바꾸지 않았습니다.
- 분리된 정면·측면 이미지는 몸체 비례를 보는 근접 프레이밍입니다. 높은 운반 스택 전체 확인에는 아래 원본 Game View를 사용합니다.

## 실제 Unity Play Mode 검증

Unity **6000.3.10f1**에서 원본과 최종 씬을 프로젝트 내부 `Library/HUDAudit/Project` 격리 복제본으로 실행했습니다. 실제 사용자 저장 대신 `Library/CharacterAudit/test-save`를 사용했습니다.

- 정지/미운반, 3/4/5개 운반을 1920×1080과 960×540으로 비교.
- 검증용 가상 Keyboard에 S/A/UpArrow/RightArrow 상태를 넣고 원래 PlayerMovement.Update → ReadKeyboardInput → FixedUpdate → Rigidbody 경로를 실행했습니다. 이동 거리 약 1.86~2.15, 회전 Y=180/270/0/90 및 CameraFollow 실제 이동을 확인했습니다. 테스트에서만 Input System 이벤트 모드를 수동으로 사용했습니다. 물리 키보드를 직접 누른 검사는 아닙니다.
- 원래 시작 위치 바로 뒤에는 기존 구매 패드 Collider가 있어 S 이동이 막혔습니다. 패드는 수정하지 않고 빈 바닥 구간에서 네 방향 이동을 검증했습니다.
- SortingZone 및 DeliveryZone 전달은 플레이어를 접근 위치로 옮긴 후 **실제 Physics Trigger**와 원래 전달/출고 코루틴으로 확인했습니다. 입력 1개 전달, 출고 CarryCount=0 및 재화 +100 검사 통과.
- Portrait는 테스트용 임시 정면/측면 카메라만 생성해 플레이어 레이어를 일시 분리하여 촬영했습니다. 원본 Main Camera/CameraFollow/Scene 레이어는 변경하지 않았습니다.
- HUD 포함 캡처를 위해 테스트 Canvas만 ScreenSpaceCamera를 사용했습니다. 원본 Canvas와 HUD 코드는 보존했습니다.
- 몸통·팔다리·안전모가 구분되고 발이 바닥에 닿는 것을 확인했습니다. 직원·구매 패드·표지판 등 모든 임의 위치에서의 가림 0을 보장하는 전수 검사는 아닙니다. 플레이어가 표지판 바로 앞에 서면 기존처럼 표지판 일부가 가려집니다.

## 회귀 및 보존 결과

- ProgressionTestWindow.RunBatch: 입력 1~10 적재·재정렬, 출력 두 열, 확장 5→10, Goal/구매 패드/UI 검사 통과.
- ParcelBalanceRegressionChecks **PASS 99 / FAIL 0**.
- WorkerCarryPlayModeValidation: 양쪽 직원 1/2/3개 운반, 픽업 간격·포화 대기·전달·부분 결제·출고 보상 통과. 직원의 코드/속도/간격/외형 변경 없음.
- **Save v3 JSON roundtrip 및 기존 완료·부분 결제 복원 통과**.
- 컨베이어 애니메이션 별도 Play 회귀: Lv.1~4 시간, 도중 업그레이드, pause/resume, 분류대/상자 비활성화, 연속/포화, 제거된 상자의 이전 코루틴 가드, 플레이어/직원 동시 작업 모두 통과. 출력은 새 문서 폴더의 ConveyorRegression으로 분리하여 이전 검증 원본을 덮어쓰지 않았습니다.
- 기존 파일 **501개 SHA-256 동일**, 이전 미추적 검증 파일 모두 보존.
- 기존 씬은 Player Transform 자식 목록과 MeshRenderer enabled, **2블록만 변경**. 기존 Collider/Rigidbody/CarryPoint/카메라/시설/직원/구매 패드 등 나머지 모든 기존 블록은 바이트 단위 동일. 신규 50블록은 GameObject/Transform/MeshFilter/MeshRenderer뿐.
- 새 장식 Collider/Rigidbody/Trigger **0개**. 새 Animator 및 스크립트 **0개**.
- `git diff --check` 통과. HEAD는 기준 체크포인트 그대로이고 스테이징·Commit/Push 없음.

[전체 부품 수치](parts.json) · [검증 로그](validation-results.txt) · [보존 검사](preservation-check.json) · [작업 전 Git 상태](git-before.txt)

## 정면·측면 비교

왼쪽 기존 캡슐 / 오른쪽 새 작업자, 위 정면 / 아래 측면.

![정면과 측면 전후 비교](comparison-portraits.png)

[새 정면 원본](after-front-640.png) · [새 측면 원본](after-side-640.png)

## 원본 Game View 전후 비교

정적 상태는 같은 테스트 절차를 사용했습니다. 이동·전달은 실행 타이밍에 약간의 차이가 있습니다. 초기 안전모 챙 후보는 Iteration-1에만 보관했고 아래 after는 모두 최종 외형입니다.

| 상태 | 이전 1920×1080 | 이후 1920×1080 | 이전 960×540 | 이후 960×540 |
| --- | --- | --- | --- | --- |
| 정지 / 미운반 | [보기](before-rest-1920.png) | [보기](after-rest-1920.png) | [보기](before-rest-960.png) | [보기](after-rest-960.png) |
| S 이동 | [보기](before-move-S-1920.png) | [보기](after-move-S-1920.png) | [보기](before-move-S-960.png) | [보기](after-move-S-960.png) |
| A 이동 | [보기](before-move-A-1920.png) | [보기](after-move-A-1920.png) | [보기](before-move-A-960.png) | [보기](after-move-A-960.png) |
| 위 방향키 이동 | [보기](before-move-UpArrow-1920.png) | [보기](after-move-UpArrow-1920.png) | [보기](before-move-UpArrow-960.png) | [보기](after-move-UpArrow-960.png) |
| 오른쪽 방향키 이동 | [보기](before-move-RightArrow-1920.png) | [보기](after-move-RightArrow-1920.png) | [보기](before-move-RightArrow-960.png) | [보기](after-move-RightArrow-960.png) |
| Lv.1 / 3개 운반 | [보기](before-carry-3-1920.png) | [보기](after-carry-3-1920.png) | [보기](before-carry-3-960.png) | [보기](after-carry-3-960.png) |
| Lv.2 / 4개 운반 | [보기](before-carry-4-1920.png) | [보기](after-carry-4-1920.png) | [보기](before-carry-4-960.png) | [보기](after-carry-4-960.png) |
| Lv.3 / 5개 운반 | [보기](before-carry-5-1920.png) | [보기](after-carry-5-1920.png) | [보기](before-carry-5-960.png) | [보기](after-carry-5-960.png) |
| SortingZone 전달 | [보기](before-input-transfer-1920.png) | [보기](after-input-transfer-1920.png) | [보기](before-input-transfer-960.png) | [보기](after-input-transfer-960.png) |
| 출고 및 보상 | [보기](before-delivery-transfer-1920.png) | [보기](after-delivery-transfer-1920.png) | [보기](before-delivery-transfer-960.png) | [보기](after-delivery-transfer-960.png) |
