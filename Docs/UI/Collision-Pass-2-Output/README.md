# Collision Pass 2 — OUTPUT

OUTPUT 플랫폼/표지판에 INPUT과 같은 플레이어 전용 충돌을 추가했다. 사용자 승인에 따라 OUTPUT 본체 접촉 시에만 작동하는 근거리 픽업 접근 보완도 추가했다. 기존 INPUT, 상자 Collider/상태 규칙, PlayerCarry, 직원 AI 및 플레이어 물리 설정은 수정하지 않았다.

## 변경 파일과 Hierarchy

- Assets/_Project/Scenes/MainScene.unity: OutputCollisionRoot 및 Collider/접근 보완 컴포넌트 연결
- Assets/_Project/Scripts/Parcel/OutputPickupAccess.cs 및 .meta: OUTPUT 전용 접촉 픽업
- Docs/UI/Collision-Pass-2-Output/: 이번 검증 자료

```
OutputCollisionRoot (Scene root, scale 1)
├─ PlatformBody [BoxCollider + OutputPickupAccess]
├─ SignBracket [BoxCollider]
├─ SignStem [BoxCollider]
├─ SignBorder [BoxCollider]
├─ SignFace [BoxCollider]
└─ SignAccent [BoxCollider]
```

기존 Scene 블록은 SceneRoots의 루트 참조 목록 1개만 수정했고, 신규 블록 21개를 추가했다. 기존 플랫폼·표지판 Renderer/Transform 및 INPUT 충돌체 블록은 바이트 단위로 보존했다.

## Collider 구성

전부 Layer 9 PlayerObstacle, isTrigger=false, 신규 Rigidbody 없음. excludeLayers=`~(1<<8)`로 PlayerBody(8)만 반응하며 직원(Default)은 제외한다. 기존 PlayerObstacleFoot와 레이어/매트릭스 설정은 재사용하고 변경하지 않았다.

| 부품 | 월드 중심(근삿값) | 크기 | 회전 |
| --- | --- | --- | --- |
| PlatformBody | (3.5,0.126,4.75) | (1.70,0.252,3.10) | 0 |
| SignBracket | (3.5,0.18,2.93) | (0.22,0.16,0.55) | 0 |
| SignStem | (3.5,0.36,2.81) | (0.16,0.42,0.12) | 0 |
| SignBorder | (3.5,0.63,2.79) | (1.98,1.54,0.09) | X10° |
| SignFace | (3.5,0.64,2.73) | (1.88,1.44,0.02) | X10° |
| SignAccent | (3.5,1.30,2.83) | (1.68,0.04,0.01) | X10° |

INPUT 방식과의 차이는 플랫폼 본체 치수와 OUTPUT 전용 접근 보완뿐이다. OUTPUT은 표지판 받침이 OutputVisualRoot 하위에 있으므로 본체 경계 합산에서 Sign 부품을 제외했다. 전체 자식을 합산해 빈 공간까지 막는 큰 벽을 만들지 않았다. 크기는 기존 본체 Renderer 경계, 표지판은 각 원래 도형의 Mesh 경계/회전으로 계산했다. 정확한 생성 코드는 Validation/OutputCollisionBuild.cs.txt에 있다.

## OUTPUT 전용 접근 픽업

처음에는 충돌체만 추가했으나, 플랫폼의 폭과 표지판 때문에 기존 1.0 크기 픽업 Trigger에 닿기 전에 플레이어가 막혔다. 격리된 Play Mode에서 1/5/10개 모두 취득 0개를 확인한 후, 사용자의 명시적 승인을 받아 접근 보완을 추가했다. 초기 시안 proposed-scene-blocks.json은 당시 충돌체만의 기록이며 최종 Scene을 대신하지 않는다.

- 컴포넌트는 **PlatformBody에만** 있다. OnCollisionEnter/Stay의 실제 접촉 때만 실행한다. 표지판 접촉이나 단순 근처 대기로는 실행하지 않는다.
- 충돌 상대 Rigidbody에 PlayerCarry가 있어야 하며, Full 또는 Pause이면 처리하지 않는다.
- 기존 OutputPoint 직속 자식이고 Sorted, IsAvailable, 기존 픽업 Collider가 켜진 상자만 대상으로 한다.
- 플레이어 Collider 표면과 상자 Collider 표면 간 거리가 **0.35 이하**인 후보 중 가장 가까운 것만 고른다. 반대편 열을 원격으로 가져오는 방식이 아니다.
- 선택된 원래 상자 Collider를 PlayerCarry의 기존 OnTriggerStay 처리로 전달한다(SendMessage). PlayerCarry 자체는 변경하지 않았다. 기존 용량, nextPickupTime, 0.3초 간격, IsAvailable 검사, PickUpBox 및 부모 변경을 그대로 사용한다.
- 추가 목록·독립 타이머·복제 상자는 없다. 기존 Trigger와 접촉 경로가 동시에 호출되어도 첫 픽업 즉시 바뀌는 IsAvailable과 같은 nextPickupTime이 중복을 막는다.
- 정렬/간격/운반 위치는 기존 SortingStation 및 PlayerCarry가 계속 관리한다. 먼 열의 상자가 기존 재정렬로 실제 가까워진 뒤에는 정상적으로 픽업될 수 있다.

## 실제 Play Mode 검사

Unity 6000.3.10f1의 격리 프로젝트에서 최종 원본 Scene/스크립트를 복사해 검사했다. 기존 FixedUpdate에 자동 방향 입력을 주입하고 실제 Rigidbody/CameraFollow를 실행했다. 캡처는 1920×1080 및 960×540 Main Camera RenderTexture이며 Editor Game View 창 자체의 스크린샷은 아니다. 물리 검사 이미지에는 Overlay HUD가 포함되지 않는다. 원본 카메라/HUD 에셋은 수정하지 않았다.

- 변경 전 재현: 새 OUTPUT Solid만 꺼 두면 Player가 Z=6.36까지 통과했다.
- 변경 후: 정면 Z=2.19, 왼쪽 X=2.21, 오른쪽 X=4.79, 뒷면 Z=6.74에서 정지했다. Y=1.00으로 플랫폼을 타고 올라가지 않았으며 정지 후 회전 변화 <0.05°.
- 1개: 첫 열 상자 1개 픽업, OUTPUT 카운트 0 확인.
- 5개: 측면 접촉을 유지해 5개 모두 픽업, OUTPUT 카운트 0 확인.
- 10개: 최대 운반량 5개에서 정지, OUTPUT 5개 유지. 추가 대기해도 더 집지 않음.
- 각 픽업 시각과 원본 상자 InstanceID를 추적해 중복 0, 용량 초과 0, 연속 픽업 간격 약 0.3초 이상을 검사했다.
- 기존 Trigger만으로 접근하는 픽업 검사 통과.
- 테스트에서 기존 Trigger와 플랫폼 접촉을 동시에 발생시켜 같은 상자가 정확히 한 번만 집히는 것을 검사했다. 이 중복 검사만 상자 위치를 테스트 중 임시 배치했고 원본 적재 좌표는 변경하지 않았다.
- 먼 상자 제외 검사에서는 재정렬로 가까워지는 것을 방지하려고 테스트 중 Station Update를 잠시 중지했다. 표면 거리 밖의 상자는 집지 않았고, OUTPUT이 빈 상태에서도 픽업하지 않았다.
- Pause/재개 검사 및 표지판-플랫폼 양쪽 모서리에서 역방향 입력으로 빠져나오는 검사. 상세 결과는 play-results.txt 참조.
- 직원 양쪽 1/2/3개 수집 간격·이동·픽업·전달 회귀 통과.
- 최종 컴포넌트가 연결된 MainScene의 컨베이어 4개 레벨, Full 대기/재개, 연속 처리, Pause/재활성, 양 직원 동시 이동 및 플레이어 전달 회귀 통과.
- 진행/Goal/패드 28개 및 구매·업그레이드·Save v3 등 99 PASS / 0 FAIL. v3 왕복/MAX/부분 결제·구버전 호환 포함. 개인 저장 파일 대신 Library 안의 격리 저장 경로만 사용했다.

play-results.txt / final-regression-results.txt / workers-save-results.txt 및 Validation/의 재현 코드 사본에 근거를 보관했다. 소스에서 COLLISION_PLAY_PASS는 검사 실행 종료 표시이며, 세부 PASS/카운트도 함께 확인했다.

## 이미지

[변경 전](before-960.png) / [정면](after-front-960.png) / [왼쪽](after-left-960.png) / [오른쪽](after-right-960.png) / [뒷면](after-back-960.png)

[1개 적재](stack-1-960.png) / [5개 적재](stack-5-960.png) / [10개 적재](stack-10-960.png)

[1개 픽업 후](pickup-1-960.png) / [5개 픽업 후](pickup-5-960.png) / [10개에서 5개 운반](pickup-10-960.png)

[왼쪽 모서리](corner-left-960.png) / [오른쪽 모서리](corner-right-960.png). 같은 이름의 -1920.png도 저장했다. 직원 동시 작업 이미지는 ConveyorRegression/에 있다.

## 보존과 Git

preservation.json에 기존 파일 SHA-256 및 Scene 블록 대조 결과를 저장했다. 기존 파일 중 MainScene의 허용 부분 외 변경/누락 없음. INPUT, Player/직원, 상자 Collider 및 상태 코드, 적재 좌표, 운반점 (0,1.25,0.85), 팔 0.2초 전환, 정지 회전 수정, 구매/Save 코드는 유지했다. 브랜치 codex/ui-visual-pass-1, HEAD e9449aab 유지. Stage/Commit/Push/이력 변경 없음. 백업 ParcelTycoon 프로젝트는 수정하지 않았다.
