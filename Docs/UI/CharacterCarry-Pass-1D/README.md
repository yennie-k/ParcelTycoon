# Character Carry Pass 1-D — 플레이어 전방 운반

플레이어의 실제 운반 상자를 로컬 +Z 방향으로 배치하고, 양팔이 상자 뒤쪽 아래를 받치는 자세를 추가했다. 직원 외형·운반점·걷기 애니메이션은 변경하지 않았다.

- 작업 프로젝트: `C:\Unity\Projects\my\ParcelTycoon-UI`
- 브랜치: `codex/ui-visual-pass-1`
- 유지한 HEAD: `e9449aab2864cfb3efb7855dd6f61473875867f3`
- 검증 Unity: `6000.3.10f1` / 실제 Play Mode
- Commit, Push, Stage, Merge, 이력 재작성 없음

## 변경 파일

| 파일 | 변경 |
| --- | --- |
| `Assets/_Project/Scenes/MainScene.unity` | 플레이어 CarryPoint 위치, 팔 아래 CarryPoseL/R, PlayerCarryVisual 연결 |
| `Assets/_Project/Scripts/Player/PlayerCarryVisual.cs` | 플레이어 전용 시각적 자세 레이어 |
| `Assets/_Project/Scripts/Player/PlayerCarryVisual.cs.meta` | 신규 스크립트 GUID |
| `Docs/UI/CharacterCarry-Pass-1D/` | 이번 검증 결과·캡처·검사 코드 사본 |

기존 미커밋 MainScene의 변경 위에 이번 수정만 병합했다. 기존 Scene 블록 중 수정한 것은 CarryPoint Transform, CharacterVisualRoot의 컴포넌트 목록, 양쪽 ShoulderPivot의 자식 목록, 양쪽 Arm의 부모 참조 등 6개다. 신규 블록은 두 Pivot의 GameObject/Transform 4개와 자세 컴포넌트 1개다. 그 외 Scene 블록은 작업 전 바이트를 유지했다.

## 운반 구조와 좌표

`PlayerCarry`는 운반 상자 원본을 CarryPoint의 자식으로 두고, 각 상자를 `(0, index * 1.05, 0)`에 배치한다. 운반 중 Collider는 비활성화되며 `IsAvailable`은 false다. 이번 작업은 이 기존 규칙을 그대로 사용한다. 상자 복제나 매 프레임 상자 좌표를 덮어쓰는 코드는 추가하지 않았다.

| 항목 | 기존 | 변경 후 |
| --- | --- | --- |
| 플레이어 CarryPoint 로컬 위치 | `(0, 1.8, -0.8)` | `(0, 0.93, 0.97)` |
| CarryPoint 로컬 회전 / 크기 | `(0,0,0)` / `(1,1,1)` | 동일 |
| Scene 기본 Player `(0,1,0.5)`에서 첫 상자 월드 중심 | `(0,2.8,-0.3)` | `(0,1.93,1.47)` |
| 수직 적재 간격 | `1.05` | 동일 |
| 운반량 | `3 / 4 / 5` | 동일 |
| 상자 크기·색상·부모·상태·충돌 처리 | 기존 ParcelBox | 동일 |

방향 기준은 카메라가 아닌 **Player Transform의 +Z**다. 기존 Rigidbody 회전이 Player와 그 자식 CarryPoint를 회전시키므로 상자도 함께 방향을 바꾼다. PlayerMovement의 입력·회전·속도 코드는 수정하지 않았다.

플레이어 Y=1일 때 첫 상자의 바닥은 월드 Y=1.43이다. 정면 기준 첫 상자의 뒤쪽 Z=0.47, 안전모의 가장 앞쪽 Z=0.44로 약 0.03의 공간이 있다. 1~5개 상자와 머리·안전모·몸통·다리의 Renderer bounds 비겹침을 검사했다. 팔 끝은 의도적으로 첫 상자의 뒤쪽 아래 모서리 가까이 배치한다.

```text
Player [기존 Rigidbody / CapsuleCollider / PlayerMovement / PlayerCarry]
├─ CarryPoint                           local (0, 0.93, 0.97)
│  └─ ParcelBox 원본들                  local Y = index * 1.05
└─ CharacterVisualRoot
   ├─ CharacterWalkVisual               기존 코드 그대로, 실행 순서 200
   ├─ PlayerCarryVisual                 신규, 실행 순서 300
   ├─ 기존 머리 / 안전모 / 몸통 등
   ├─ ShoulderPivotL                    기존 걷기 회전
   │  └─ CarryPoseL                      신규 자세 레이어, 기본 local identity
   │     └─ ArmL                        기존 위치·회전·크기 그대로
   ├─ ShoulderPivotR
   │  └─ CarryPoseR
   │     └─ ArmR
   ├─ HipPivotL                         기존 걷기 그대로
   └─ HipPivotR                         기존 걷기 그대로
```

## 팔 자세

- 상자 0개: CarryPose는 identity로 복귀하며 기존 팔 ±12°, 다리 ±22° 걷기를 유지한다.
- 상자 1개 이상: 양팔의 어깨 기준 합성 회전을 **X=-128°, Y=Z=0°**로 유지한다. 아래를 향한 기존 팔을 전방·약간 위쪽으로 올리는 방향이다.
- 기존 ShoulderPivot의 걷기 회전을 자세 자식에서 역회전으로 상쇄한다. 운반 중에도 공유 걷기 컴포넌트는 그대로 동작하고, 다리 동작은 계속된다.
- `PlayerCarry.HasBox`를 읽어 0~1 blend를 `Time.deltaTime / 0.2`로 이동시키고 `SmoothStep`과 Quaternion Slerp로 자세를 전환한다. 들기와 모두 내려놓기의 완전 전환은 약 0.2초다. 도중 상태가 바뀌면 현재 blend에서 이어 전환한다.
- `Time.deltaTime <= 0`이면 자세·blend를 진행시키지 않는다.
- 신규 Pivot은 원점·회전 0·크기 1이며, 팔의 길이·도형·Material은 바꾸지 않았다. 신규 Collider/Rigidbody/Trigger는 0개다.

## Play Mode 검증

격리 프로젝트 `Library/HUDAudit/Project`에 최종 에셋을 복사해 검사했다. 실제 MainScene의 Rigidbody 물리 이동, 기존 FixedUpdate 방향 전환, CameraFollow, ParcelBox, SortingZone, DeliveryZone을 실행했다. 방향 벡터는 자동 검사 코드에서 기존 이동 메서드에 주입했다. 사람이 키보드를 눌러 수행한 수동 테스트는 아니다.

1920×1080과 960×540 캡처는 Play Mode의 **실제 Main Camera + CameraFollow**를 지정 크기의 RenderTexture에 렌더한 것이다. Editor Game View 창 자체를 촬영한 화면은 아니다. HUD 캡처를 위해 격리된 런타임 Canvas만 Screen Space Camera로 연결했다. 원본 카메라/Canvas 에셋은 변경하지 않았다. 정면·측면 보조 이미지는 테스트 전용 카메라로 플레이어만 렌더했다.

| 검사 | 결과 |
| --- | --- |
| 빈손 걷기 및 정지 | 팔 약 ±12°, 다리 약 ±22° 확인, 정지 후 기본 자세 복귀 |
| 첫 상자 픽업 | 기존 OnTriggerStay 경로 검사, 약 0.20초에 양팔 -128° 도달 |
| 3 / 4 / 5개 운반 | 용량, 부모, 간격 1.05, 원본 상자 수, Collider 비활성, 회전·크기 정상 |
| 운반 중 걷기 | 양팔 합성 -128° 유지, 다리 최대 약 22° |
| 네 방향 이동·회전 | 기존 Rigidbody 이동/회전으로 운반점의 로컬 전방 일치 |
| 일시정지/재개 | timeScale=0 동안 걷기·팔 자세·blend 동결 후 정상 재개 |
| 입고·출고 앞쪽 접근 | 실제 위치와 CameraFollow 도착 확인, 낮은 플랫폼/표지판 위로 상자 바닥이 통과 |
| 입고 전달 | 실제 Rigidbody 이동으로 SortingZone Trigger 진입, 5개 전달 후 빈손 자세 복귀 |
| 출고 전달 | 실제 물리 Trigger 진입으로 분류 완료 3개 출고, +300원, 빈손 자세 복귀 |
| 기존 진행/Goal/패드 | 28개 검사 통과 |
| 구매/업그레이드/Save | 99 PASS / 0 FAIL, v1·v2 호환 및 Save v3 왕복·MAX·부분 결제 복원 포함 |
| 직원 회귀 | 양 직원 1/2/3개 픽업 간격·이동·전달·결제/보상 통과 |
| 분류/컨베이어 회귀 | Lv.1~4, 진행 중 업그레이드, Full 대기/재개, 일시정지, 비활성/재활성, 연속 분류, 동시 작업 통과 |

컨베이어 실제 측정 시간: 2.0002 / 1.6003 / 1.2002 / 0.8005초. 기존 로직은 바꾸지 않았다. 상세 수치는 [play-results.txt](play-results.txt), [regression-results.txt](regression-results.txt), [conveyor-results.txt](conveyor-results.txt)에 기록했다. 재현용 자동 검사 사본은 `Validation/`에 있다.

검사 세이브는 `Library/CarryAudit/test-save` 및 `Library/CarryAudit/balance-save`로 격리했다. 사용자의 실제 저장 파일에는 접근하지 않았다. 원본 SaveManager·SaveData·저장 구조는 변경하지 않았다. 기존 회귀 실행은 과거 문서 덮어쓰기 가능성 때문에 자동 승인 검토에서 한 차례 차단되어, 클래스 사본과 새 출력 경로를 검토한 안전한 별도 검사본으로 실행했다.

## 화면 비교

변경 전 이미지는 격리된 Play Mode에서 보존한 기존 운반점과 팔 자세를 재현한 렌더다. 변경 후와 같은 모델·재질·카메라를 사용했다.

| 상태 | 1920×1080 | 960×540 |
| --- | --- | --- |
| 변경 전 1개 | [화면](before-carry-1-1920.png) | [화면](before-carry-1-960.png) |
| 변경 후 1개 | [화면](after-carry-1-1920.png) | [화면](after-carry-1-960.png) |
| 변경 후 3개 | [화면](after-carry-3-1920.png) | [화면](after-carry-3-960.png) |
| 변경 후 4개 | [화면](after-carry-4-1920.png) | [화면](after-carry-4-960.png) |
| 변경 후 5개 | [화면](after-carry-5-1920.png) | [화면](after-carry-5-960.png) |
| 빈손 걷기 | [화면](empty-walk-1920.png) | [화면](empty-walk-960.png) |
| 입고 접근 | [화면](input-approach-1920.png) | [화면](input-approach-960.png) |
| 출고 플랫폼 접근 | [화면](output-approach-1920.png) | [화면](output-approach-960.png) |
| 실제 입고 전달 중 | [화면](input-real-transfer-1920.png) | [화면](input-real-transfer-960.png) |
| 실제 배송 구역 출고 중 | [화면](delivery-real-unload-1920.png) | [화면](delivery-real-unload-960.png) |
| 모두 내려놓은 후 | [화면](after-unload-empty-1920.png) | [화면](after-unload-empty-960.png) |

[기존 측면](before-side.png) / [변경 후 측면](after-side.png) / [변경 후 정면](after-front.png). 네 방향 이동 캡처는 `direction-*.png`, 분류 복합 작업 캡처는 `ConveyorRegression/`에 있다.

정면에서 상자가 얼굴을 가리는 것은 화면상의 가림이며, 모델끼리의 관통은 아니다. 5개 수직 적재는 기존 간격을 유지하므로 실루엣이 길고, 일부 카메라 방향에서는 상단 상자가 Goal HUD 뒤에 가려진다. 카메라·HUD·간격은 요청대로 유지했다.

입고·출고의 낮은 플랫폼과 표지판을 향한 접근은 확인했다. 운반 중 상자의 기존 Collider 비활성 규칙은 유지하므로, 길게 내민 상자를 높은 컨베이어 프레임에 밀어 넣는 임의의 모든 경로까지 막는 장애물 회피 기능은 추가하지 않았다. 그 경로에 대한 무관통 보장은 이번 검사 결과에 포함하지 않는다.

## 보존 확인

작업 전 782개 파일의 SHA-256을 기록해 대조했다. 이번 허용 대상 MainScene 외에는 변경·누락이 없다. 여기에는 기존 미추적 검증 원본 및 CharacterVisual/WorkerVisual/CharacterWalkVisual 작업이 포함된다. MainScene은 기존 블록별 비교로 이번 6개 블록 수정 및 5개 블록 추가만 허용했다. 신규 스크립트 GUID 참조와 `.meta`를 확인했으며 `git diff --check`를 통과했다. Index는 비어 있고 브랜치와 HEAD는 작업 전과 같다.

백업 프로젝트 `C:\Unity\Projects\my\ParcelTycoon`는 수정하지 않았다. 기존 직원 Prefab·공유 걷기 스크립트·게임플레이 코드·시설·물리·UI·카메라·Save v3의 파일 바이트는 보존했다. 이번 수정은 플레이어의 운반점과 시각적 팔 자세에 한정된다.
