# Collision Pass 1

플레이어만 INPUT 시설과 놓인 상자에 막히도록 충돌을 추가했다. 기존 픽업 Trigger·적재·운반·직원 이동 조건은 유지했다. Commit/Push/Stage 없음.

## 원인

- Player는 동적 Rigidbody와 CapsuleCollider로 이동하며, PlayerMovement는 수평 linearVelocity를 설정한다. Transform을 직접 밀어 넣는 이동 코드는 아니다. 기존 X/Z 회전 고정과 정지 Y 회전 방지도 보존했다.
- ParcelBox는 Rigidbody가 없는 1×1×1 상자이며 기존 BoxCollider는 **Trigger**다. 바닥/OUTPUT에서 픽업을 감지하고, INPUT/운반/분류 중에는 꺼진다. 따라서 물리적인 벽 역할을 하지 않았다.
- SortingZone의 기존 Collider도 물류 감지 Trigger다. InputVisualRoot와 표지판/SignStem에는 별도 충돌체가 없었다.
- 기존 Physics Layer Collision Matrix는 모든 레이어의 충돌을 허용한다. 관통 원인은 매트릭스 차단이 아니라 일반 충돌체의 부재다.
- 직원은 Transform.position = Vector3.MoveTowards 방식으로 이동하며 물리 장애물 우회를 하지 않는다. 새 충돌체를 직원에게도 적용하는 방식을 피했다.

## 변경 파일과 구조

1. `Assets/_Project/Scenes/MainScene.unity`: Player 레이어, 발 충돌체, 별도 InputCollisionRoot 추가.
2. `Assets/_Project/Scripts/Parcel/ParcelBox.cs`: 기존 Trigger와 별도로 플레이어 전용 자식 충돌체를 생성하고 상태에 맞춰 켜고 끈다.
3. `ProjectSettings/TagManager.asset`: 비어 있던 레이어 8/9를 PlayerBody/PlayerObstacle로 명명.
4. 이번 `Docs/UI/Collision-Pass-1/` 자료.

```text
Player (PlayerBody 레이어 8, 기존 Rigidbody/CapsuleCollider)
├─ PlayerObstacleFoot (신규 BoxCollider, 레이어 8)
├─ CarryPoint (0,1.25,0.85) — 유지
└─ CharacterVisualRoot — 유지

InputCollisionRoot (Scene root, scale 1)
├─ PlatformBody
├─ SignFace
├─ SignStem
├─ SignBracket
├─ SignAccent
└─ SignBorder

ParcelBox (원래 레이어·픽업 Trigger·Renderer 유지)
└─ PlayerCollision (Awake 생성, BoxCollider, 레이어 9)
```

SortingZone의 비균일 Scale을 상속하지 않도록 충돌 프록시는 Scene root에 따로 두었다. 기존 InputVisualRoot 및 표지판 Renderer/Transform은 변경하지 않았다. Scene의 기존 블록은 Player GameObject 레이어, Player Transform의 자식 목록, SceneRoots의 루트 목록 등 3개만 수정했다. 신규 내장 Scene 블록은 23개다.

## Collider 목록

아래 신규 Collider는 모두 **BoxCollider / isTrigger=false / 신규 Rigidbody 없음**이다. 크기 단위는 Unity 월드 단위이며 Foot만 Player 로컬 기준이다. 표지판은 기존 X=10° 방향에 맞춰 배치했다. 정밀 값은 Scene 및 `play-results.txt`를 참조한다.

| 이름 | 중심 | 크기 | 회전 |
| --- | --- | --- | --- |
| PlatformBody | (-3,0.1,3) | (2.96,0.20,1.97) | 0 |
| SignFace | (-3,0.64,1.73) | (1.88,1.44,0.02) | X=10° |
| SignStem | (-3,0.36,1.81) | (0.16,0.42,0.12) | 0 |
| SignBracket | (-3,0.18,1.93) | (0.22,0.16,0.55) | 0 |
| SignAccent | (-3,1.30,1.83) | (1.68,0.04,0.01) | X=10° |
| SignBorder | (-3,0.63,1.79) | (1.98,1.54,0.09) | X=10° |
| PlayerObstacleFoot | local (0,-0.8,0) | (0.65,0.35,0.65) | Player 방향 |
| ParcelBox/PlayerCollision | local (0,0,0) | (0.96,0.96,0.96) | 상자 방향 |

플랫폼 Collider를 위로 부풀려 보이지 않는 벽을 만들지 않았다. 대신 플레이어 발 부분에 낮은 BoxCollider를 더해 기존 캡슐의 둥근 밑면이 낮은 플랫폼을 타고 넘어가는 것을 막았다. 이 발 충돌체는 새 PlayerObstacle에만 반응하며 바닥/직원/구매 패드/기존 Trigger와는 충돌하지 않는다. 기존 CapsuleCollider와 Rigidbody 설정은 그대로다. 측면/뒷면 밀착에서 Player Y가 약 1.08까지 올라가는 접촉은 관찰했지만 플랫폼 위로 넘어가지는 않았다.

## 레이어와 상태별 처리

전역 Collision Matrix는 **변경하지 않았다**. Unity 6 Collider.excludeLayers로 새 충돌체의 영향을 제한한다.

- Player Root/Foot: 레이어 8 `PlayerBody`.
- 시설/상자 새 Collider: 레이어 9 `PlayerObstacle`, 레이어 8 외 전부 제외 (`~(1<<8)`). 따라서 직원(Default), 상자끼리, 다른 시설에는 힘을 주지 않는다.
- Foot는 레이어 9 외 전부 제외 (`~(1<<9)`).
- 원래 Player Capsule은 기존처럼 바닥·기존 시설·픽업/구매 Trigger와 반응한다. 기존 상자의 원래 레이어와 Trigger는 변경하지 않았다.

| 상태 | 기존 픽업 Collider | 새 플레이어 전용 Solid |
| --- | --- | --- |
| 바닥 미분류 상자 | Trigger 켜짐 | 켜짐 |
| INPUT 적재 | 꺼짐 | 켜짐 |
| OUTPUT 적재 | Trigger 켜짐 | 켜짐 |
| 플레이어/직원 운반 | 꺼짐 | 꺼짐 |
| Sorting | 꺼짐 | 꺼짐 |
| 분류 완료 | Trigger 켜짐 | 켜짐 |

원래 Trigger의 1.0 크기보다 Solid를 0.96으로 작게 두어, 충돌 직전 픽업 Trigger가 감지할 공간을 확보했다. 물체를 관통해야만 픽업할 수 있는 구조를 피했다. 상태 전환 메서드 안에서 동기적으로 갱신하므로 운반 후 다음 프레임까지 자기 몸과 충돌하는 구간이 없다. 상자는 기존처럼 Rigidbody가 없고 상자끼리 새 충돌을 하지 않으므로 적재가 밀리거나 무너지지 않는다.

직원 경로·속도·거리·AI는 수정하지 않았다. 직원의 레이어는 새 Solid에서 제외되고, 운반 상자 Solid도 꺼진다. 그래서 직원이 기존 경로를 그대로 사용하는 것과 새 플레이어 장애물이 양립한다.

## 실제 Play Mode 검증

Unity 6000.3.10f1의 격리 프로젝트에서 최종 에셋으로 실행했다. 실제 Rigidbody/물리 시뮬레이션을 사용하며 방향 입력은 자동 드라이버가 기존 FixedUpdate에 전달한다. 바닥 상자 충돌 자체를 볼 때만 테스트 코드에서 자동 픽업 시간을 늦추고, 다음 단계에서는 정상 픽업을 허용했다. 원본 픽업 코드·간격은 변경하지 않았다.

- 변경 전 재현: 새 시설 Solid만 테스트 중 꺼 둔 상태에서 INPUT을 통과, Player Z=4.11.
- 변경 후: 정면 표지판 앞 Z=1.19, 측면 X=-4.81, 뒷면 Z=4.31에서 멈춤. 정지 후 Y 회전 변화 <0.05°.
- 바닥 상자: 정면 Z=-4.98에서 막힘, 측면도 막힘, 이후 정상 접촉 픽업 및 운반 Solid 비활성 확인.
- INPUT 5/10개는 실제 TryAddInputBox와 기존 Anchor 배치를 사용해 Solid 켜짐을 검사했다.
- OUTPUT 5/10개는 기존 StackPosition 계산으로 배치하여 막힘 및 플레이어 접촉 픽업을 검사했다. 이 단계에서는 CompleteSorting으로 상태를 준비했다. 실제 분류 완료 과정은 별도 컨베이어 회귀에서 확인했다.
- 플랫폼 모서리를 대각선으로 누른 후 반대 입력으로 빠져나오는 검사 통과.
- **정면 중앙 표지판은 이제 장애물이다.** 기존 Trigger를 확대·이동하지 않고, 표지판을 피해 앞쪽 모서리로 접근하여 실제 Trigger로 5개를 모두 전달했다. 측면으로 자연스럽게 밀려난 최종 Player=(-4.90,1,2.70), INPUT=5.
- 일시정지·재개 및 충돌 후 정지 회전 검사 통과.
- 플레이어 1/3/4/5개 운반, 네 방향 이동, 0.2초 팔 전환, 기존 걷기, 실제 입출고/내려놓기 회귀 통과 (`CarryRegression/play-results.txt`).
- 직원 양쪽 1/2/3개 수집·픽업 간격·전달·부분 결제/보상 검사 통과.
- 진행/Goal/구매 패드 검사 28개 및 구매·업그레이드·저장 검사 99 PASS / 0 FAIL. Save v3 왕복/MAX/부분 결제·구버전 호환 포함.
- 컨베이어 Lv.1~4 시간, Full 대기/재개, 연속 분류, 비활성/재활성, Pause, 플레이어 전달 및 직원 양쪽 동시 작업 통과.

저장 테스트는 Library의 별도 경로만 사용했다. 개인 저장 파일에는 접근하지 않았다. 모든 테스트 결과는 `play-results.txt`, `workers-save-results.txt`, `conveyor-results.txt` 및 `Validation/`의 재현 코드 사본으로 정리했다.

## 캡처와 보존

[변경 전 통과](before-platform-960.png) / [정면](after-front-960.png) / [측면](after-side-960.png) / [뒷면](after-back-960.png) / [바닥 상자 충돌](floor-box-block-960.png) / [기존 Trigger로 전달](front-handoff-960.png)

[INPUT 10개](input-stack-10-960.png) / [OUTPUT 10개](output-stack-10-960.png). 각 파일의 -1920.png가 1920×1080 자료이며, 5개 상태도 함께 저장했다. 실제 Play Mode Main Camera + CameraFollow를 RenderTexture로 렌더한 캡처이며 Editor Game View 창 자체의 스크린샷은 아니다. 물리 검사 캡처에는 Screen Space Overlay HUD가 포함되지 않는다. 카메라/HUD 에셋은 수정하지 않았다.

작업 전 파일별 SHA-256과 Scene 블록을 대조했다. 이번 3개 파일 외 기존 작업·검증 자료의 변경/누락은 없다 (`preservation.json`). 운반점, PlayerMovement의 정지 회전 수정, UI·직원·컨베이어·Anchor·Save 코드는 바이트 단위로 보존했다. 브랜치 codex/ui-visual-pass-1, HEAD e9449aab 유지. 백업 프로젝트는 수정하지 않았다.
