# 플레이어 정지 회전 수정

수정 파일은 `Assets/_Project/Scripts/Player/PlayerMovement.cs` 하나다. Scene과 현재 운반점 `(0,1.25,0.85)`, 팔 자세 및 0.2초 전환은 변경하지 않았다.

## 조사 결과와 재현 범위

Player Root는 동적 Rigidbody이며 기존 Constraints=80으로 X/Z 회전만 고정하고 Y 회전은 허용한다. 기존 이동 코드는 입력이 없으면 MoveRotation 호출을 중단하지만, 남아 있는 Y축 angularVelocity를 정리하지 않았다. 따라서 정지한 뒤에도 물리 회전이 남을 수 있었다.

충격을 주지 않은 평평한 바닥의 자동 검사에서는 0/1/3/5개 운반 모두 회전이 재현되지 않았다. 사용자가 겪은 최초 충돌·외력 상황은 특정하지 못했다. 별도 실제 Play Mode에서 Y축 회전 충격을 가하는 통제 재현으로 이 결함을 확인했다. 따라서 아래 결과는 사용자의 실제 플레이를 기록한 로그가 아니라, 동일 Scene에서 외력을 모사한 전후 비교다.

| 조건 | 기존 | 수정 후 |
| --- | --- | --- |
| 입력 정지 후 약 3.1초, 회전 충격 재현 | 누적 약 856.255°, 측정 시작 각속도 5.20696 rad/s | 0° / Y 각속도 0 |
| 빈손 / 1 / 3 / 5개 운반, 각 3.1초 정지 | 외력 없는 바닥에서는 모두 0° | 동일한 외력 재현을 각 상태에 적용해 모두 0° |
| 위·아래·좌·우 이동 후 각 3.1초 정지 | 외력 없는 바닥에서는 0° | 모두 0° |
| CharacterVisualRoot 로컬 Y | 0° | 0° 유지 |

`before.txt`, `after.txt`에 측정값을 기록했다. Quaternion 변화량도 검사하므로 Euler 0/360° 표기 차이와 구분했다.

PlayerCarry/ParcelBox는 상자를 CarryPoint 자식으로 배치한다. 상자 회전 초기화는 상자 자신에만 적용되며 부모로 역전파되지 않는다. 현재 런타임에 플레이어를 계속 Rotate하는 상자 회전 기능은 없었다. Editor의 SortingStatusUIValidation 회전 검사는 테스트용 입고 Transform에만 적용된다. CharacterWalkVisual은 어깨/엉덩이 Pivot, PlayerCarryVisual은 그 아래 팔 자세 Pivot만 회전하며 Root/CharacterVisualRoot Y를 갱신하지 않는다. BillboardUI 및 직원의 의도된 회전은 수정하지 않았다.

## 최소 수정

- FixedUpdate 시작에서 Rigidbody Y축 각속도만 0으로 정리한다. X/Z 각속도, Constraints, Collider, Rigidbody 직렬화 설정은 그대로다.
- 직전 물리 프레임 대비 실제 수평 이동량을 기록한다. 입력과 실제 수평 속도 0.02 units/s 초과 조건이 모두 만족될 때만 기존 LookRotation/Slerp/MoveRotation을 실행한다.
- 이동 시작 첫 물리 스텝은 위치 변화가 확인된 다음 회전을 시작한다. 기존 이동 벡터·속도·키보드/조이스틱 처리·회전 보간 계수는 유지했다.
- 정지하면 마지막 방향을 유지한다. Root가 안정되므로 자식 운반점과 상자도 같은 방향을 유지한다.

## 검증

Unity 6000.3.10f1의 격리 프로젝트에서 실제 MainScene 물리 시뮬레이션을 실행했다. 검사 드라이버가 물리 프레임마다 기존 FixedUpdate에 방향 벡터를 넣는 자동 검사이며 수동 키보드 테스트는 아니다.

- 빈손, 1/3/5개: 각 상태에 회전 충격을 가한 직후 정지하여 3.1초 동안 Root 회전 누적 <0.05° 및 VisualRoot 로컬 회전 유지 검사.
- 위/아래/좌/우 방향 변경 후 정지: 각각 3.1초 변화 <0.05° 검사.
- 일시정지/재개 및 상자 제거 후 정지 검사.
- 운반 회귀: 1/3/4/5개와 네 방향 이동, 약 0.2초 팔 전환, 다리 걷기, 부모/간격/상태/Collider, Pause, 실제 SortingZone/DeliveryZone 물리 진입 및 내려놓기 후 복귀. `CarryRegression/play-results.txt` 및 두 해상도의 캡처 참조.
- 진행/구매/Save v3 및 기존 컨베이어 회귀는 `regression-results.txt` 참조. 테스트 저장 경로는 Library 아래 격리 폴더이며 개인 저장 데이터에는 접근하지 않았다.

재현 검사 소스 사본은 `Validation/`에 보관했다. 런타임에 새 애니메이션이나 그래픽을 추가하지 않았다.

기존 미커밋 작업과 미추적 검증 자료는 파일별 SHA-256으로 보존 여부를 확인했다. `preservation.json` 참조. 브랜치 `codex/ui-visual-pass-1`, 체크포인트 `e9449aab`를 유지하며 Commit/Push/Stage는 하지 않았다. 백업 ParcelTycoon 프로젝트는 수정하지 않았다.
