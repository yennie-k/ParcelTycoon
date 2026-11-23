# Interaction / Collision Pass

**최종 반영: 1단계 플레이어 접근 개선만 완료. 2단계 직원 충돌 후보는 안전성 검사에서 물류 중단이 확인되어 전부 원복했다.** 직원은 작업 전 방식으로 동작하며, 직원 충돌이 완료된 상태가 아니다.

## 1단계 — 최종 적용

| 항목 | 기존 | 변경 후 |
| --- | --- | --- |
| OUTPUT 상자 표면 간격 | 0.35 | **0.6** |
| OUTPUT 접근 판정 | 플랫폼 본체 접촉 | 기존 접촉 + 기존 시설 표면에서 0.6 이내 근접 |
| INPUT 전달 접근 | 기존 SortingZone Trigger 진입 | 기존 Trigger + 기존 시설 표면에서 **0.6** 이내 |
| INPUT 허용 작업 | 운반 중 Unsorted 전달 | 동일. INPUT 상자 픽업/제거 기능 추가 없음 |
| 물리 충돌체 크기·Layer | Collision Pass 1/2 | 변경 없음 |
| 플레이어 픽업/전달 간격 | 0.3초 | 동일, 각 접근 경로가 같은 간격을 공유 |

거리는 Transform 중심 거리가 아니라 **플레이어 Collider 표면과 실제 시설/상자 Collider 표면 사이의 월드 거리**다. 1.0 크기의 상자, 지름 1.0의 플레이어와 기존 플랫폼 크기를 고려해 시험 범위의 중간값인 0.6을 선택했다. OUTPUT에서는 시설 접근과 상자 접근을 모두 만족해야 한다. 표지판 뒤의 먼 상자나 반대편 열은 거리 조건 밖이면 집지 않는다. 정면 중앙 표지판은 계속 장애물이며, 앞쪽 모서리·측면 접근을 사용한다.

### 변경 파일 및 Scene 구성

- `Assets/_Project/Scripts/Parcel/OutputPickupAccess.cs`: 접촉 픽업을 유지하고, 근접 판정과 0.6 상자 거리 조건 추가.
- `Assets/_Project/Scripts/Sorting/InputPlayerAccess.cs` 및 `.meta`: 미분류 운반 상자 전달만 요청하는 근접 센서.
- `Assets/_Project/Scripts/Sorting/SortingZone.cs`: 원래 플레이어 전달 처리를 `TryTransferPlayerBox`로 공유. Trigger 코루틴과 센서가 `nextPlayerTransferTime`을 함께 사용한다. 직원 전달 메서드는 그대로다.
- `Assets/_Project/Scenes/MainScene.unity`: 기존 InputCollisionRoot에 InputPlayerAccess를 연결하고, OutputPickupAccess에 기존 표면 Collider 6개씩을 연결했다.
- 이번 Docs 자료.

Scene의 기존 변경 블록은 InputCollisionRoot의 컴포넌트 목록과 OutputPickupAccess 설정 2개다. 신규 블록은 InputPlayerAccess MonoBehaviour 1개다. **신규 Collider/Rigidbody/Trigger/Layer는 없다.** 기존 INPUT/OUTPUT 외형과 물리 크기, 캐릭터, 운반점 `(0,1.25,0.85)`, 팔 전환 0.2초, 정지 회전 방지는 보존했다.

OUTPUT은 기존 PlayerCarry의 OnTriggerStay 픽업 처리를 재사용한다. INPUT은 기존 TakeUnsortedBox/TryAddInputBox 처리를 공유한다. 새 상자 목록이나 독립 픽업 타이머를 만들지 않았다. INPUT이 Full이면 TakeUnsortedBox 전에 중단하므로 운반 상자를 잃지 않는다. Sorted 운반 상자는 INPUT 전달 대상이 아니다.

### 실제 Play Mode 결과

Unity 6000.3.10f1의 격리 MainScene에서 실제 Rigidbody/CameraFollow를 실행했다. 자동 드라이버의 방향 입력과 테스트 배치를 사용하며, 수동 키보드 검사는 아니다.

- OUTPUT: Player `(1.95,1,4)`, 상자 표면 간격 약 **0.55**, 본체 비접촉 상태에서 기존 방식 0개 → 새 방식 1개 픽업.
- INPUT: Player `(-3,1,0.7)`의 같은 위치에서 기존 Trigger만으로 전달 0개 → 새 센서로 1개 전달. 5개 연속 전달도 통과.
- INPUT 1개, 기존 5개에 추가 전달하여 **확장 10개** 도달, Full에서 운반 상자 보존, Sorted 상자 거부, 먼 거리 비작동 통과.
- 기존 Trigger와 센서가 함께 작동할 때 입력 수량이 한 번에 1씩 증가하고 전달 간격 약 0.3초 이상 유지.
- OUTPUT 1/5/10개 적재, 기존 Trigger 경로, 접촉+근접 중복 방지, MAX 5개, 먼 상자/빈 OUTPUT 제외, Pause 통과.
- 정면·좌우·후면 충돌 유지 및 표지판/플랫폼 양쪽 모서리에서 탈출. 정지 회전 변화 <0.05°.

확장 효과는 매 프레임 실제 구매 상태에 맞춰 용량을 복원한다. 최종 10개 검사에서는 테스트 런타임의 확장 효과를 활성화했다. 단순히 SetStorageCapacity만 호출했던 초기 미확장 fixture 실패 기록은 최종 합격 근거로 사용하지 않았다. 원본 Scene의 구매 상태·가격·해금 조건은 변경하지 않았다.

최종 근거:

- [OUTPUT/INPUT 근접 및 기존 회귀](Stage1/Approach/play-results.txt)
- [INPUT 1/10개·Full·Sorted 거부·공유 간격](Stage1/boundary-results.txt)
- [같은 위치의 전후 비교](Stage1/Comparison/boundary-results.txt)

## 2단계 — 검증 후 미반영

### 확인한 직원 구조

직원 둘 다 기존 CapsuleCollider(로컬 중심 0, 반지름 0.5, 높이 2, Scale 1, Layer Default=0)를 사용한다. 입고 직원은 Kinematic Rigidbody가 있고 출고 직원은 Rigidbody가 없다. AI가 Transform.position을 직접 MoveTowards로 갱신하므로, Collider의 Layer만 바꾸어서는 이동을 안정적으로 막을 수 없다.

입고는 바닥 Unsorted 상자를 획득하고 SortingZone Trigger로 전달한다. 출고는 Sorted 상자를 획득해 배송 목적지까지 이동한다. 기존 거리 판정, 0.3초 픽업 간격, 1.5초 수집 창, 소유권 검사는 별도 상태 머신에 있다. 양쪽 운반 Anchor는 유지해야 한다.

### 시험한 후보

기존 Capsule 크기로 PlayerObstacle(9)을 Sweep하고, 시설 안의 목적지를 입고 좌측/출고 우측의 바깥 접근점으로 바꾸는 공통 이동 후보를 격리 프로젝트에서 시험했다. 실제 표면 0.6 이내에서 기존 TryTransferCarriedBox/PickUpBox를 재사용했다. 기본 왕복에서 운반량 1/2/3개가 처리되었고 프레임별 침투 깊이 <0.015 검사도 통과했다.

하지만 이것만으로는 비대상 장애물을 돌아갈 수 없었다. 추가 검사는 다음과 같다.

1. 출고 직원이 기존 방식으로 Sorted 상자 1개를 보유하고 배송 지점으로 이동.
2. 경로 중간에 해당 직원이 집을 수 없는 Unsorted 바닥 상자 1개를 테스트용으로 배치.
3. 직원은 상자 앞 `(11,1,3)`에서 멈췄다. 5초 검사 후에도 목적지까지 약 3.0, 운반 1개, 배송 보상 0이었다. 정지 후 3.5초 동안 위치 변화는 0이었다.

즉, 관통은 막아도 **물류 처리가 멈추는 조건**이 확인됐다. 역할을 바꿔 미분류 상자를 집거나, 충돌을 무시하거나, 강제 이동시키는 우회는 추가하지 않았다. 요청한 안전 조건에 따라 직원 AI 파일과 Scene 구성은 작업 전 바이트로 복원했고, 새 직원 Motor 스크립트와 `.meta`도 실제 프로젝트 Assets에서 제거했다.

- [재현 결과](Stage2/Blocked/play-results.txt)
- [중단 화면](Stage2/Blocked/blocked-route-1920.png)
- 후보 코드 사본은 `Stage2/RejectedCandidate/*.txt`에만 남겼다. 게임에 적용된 코드가 아니다.
- `Stage2/`의 기본/확장 후보 기록은 최종 직원 충돌 합격을 의미하지 않는다. 확장 후보 검사 중 최대 운반량 assertion 실패도 있어 전체 후보를 합격 처리하지 않았다.

필요한 대안은 **플랫폼과 비대상 바닥 상자의 외곽을 연결하는 제한된 경로 탐색**이다. 기존 상태 머신과 픽업 함수를 유지하되, 접근점까지의 경로가 막히면 검증된 우회 지점을 선택해야 한다. 목적지를 바깥으로 옮기는 것만으로는 부족하다. 실제 경로가 없는 경우의 대기/재탐색도 함께 검증해야 한다. 이번 최종 상태에서 직원 충돌체·Layer·경로·속도·운반 방식은 작업 전과 같다.

## 최종 회귀와 보존

직원 후보를 원복한 **최종 1단계 상태**에서:

- 진행/Goal/패드 28개, 구매·업그레이드·Save v3 등 **99 PASS / 0 FAIL**.
- 기존 직원 1/2/3개, 실시간 픽업 간격·전달·부분 결제·보상 검사 통과.
- 컨베이어 Lv.1~4, 연속 분류, Full 대기/재개, Pause/재활성, 직원 동시 작업 회귀 통과.
- 개인 저장 파일 대신 Library의 격리 테스트 저장 경로 사용. Save v3 구조는 그대로다.

[최종 회귀 로그](final-stage1-regression-results.txt) / [기존 직원 회귀](legacy-workers-results.txt).

기존 Assets/_Project, ProjectSettings, Docs/UI의 1260개 파일을 해시 대조했다. 허용한 MainScene·SortingZone·OutputPickupAccess 외 기존 파일 변경/누락 없음. 기존 직원 파일, 직원 Scene 블록, INPUT/OUTPUT Collider, 상자 상태 코드, UI·카메라·캐릭터·검증 원본은 보존했다. `preservation.json` 참조. 브랜치 codex/ui-visual-pass-1 및 e9449aab 유지. Stage/Commit/Push/이력 변경 없음. 백업 프로젝트는 수정하지 않았다.

## 화면 자료

1920×1080 및 960×540의 실제 Play Mode Main Camera + CameraFollow 렌더를 저장했다. Editor Game View 창 자체의 스크린샷은 아니며 Overlay HUD는 포함되지 않는다. 원본 카메라와 HUD 에셋은 수정하지 않았다.

| 같은 위치 비교 | 변경 전 | 변경 후 |
| --- | --- | --- |
| INPUT 정면 | [960](Stage1/Comparison/before-input-960.png) / [1920](Stage1/Comparison/before-input-1920.png) | [960](Stage1/Comparison/after-input-960.png) / [1920](Stage1/Comparison/after-input-1920.png) |
| OUTPUT 비접촉 | [960](Stage1/Comparison/before-output-960.png) / [1920](Stage1/Comparison/before-output-1920.png) | [960](Stage1/Comparison/after-output-960.png) / [1920](Stage1/Comparison/after-output-1920.png) |

변경 전 범위는 같은 런타임에서 센서를 끄거나 기존 접촉 전용 0.35 설정으로 재현했다. Collider와 캐릭터 위치는 동일하다. 다른 접근·모서리·적재 이미지는 Stage1/Approach 및 Stage1/input10-*.png에 있다. 직원 후보 화면은 최종 반영 상태가 아니라 안전성 진단 자료다. 재현 검사 소스는 Validation/에 보관했다.
