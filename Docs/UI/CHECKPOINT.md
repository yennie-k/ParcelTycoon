# 그래픽·UI 개선 중간 체크포인트

프로젝트 `ParcelTycoon-UI`, 브랜치 `codex/ui-visual-pass-1`.

이 문서는 중간 커밋에 포함한 대표 검증 자료의 색인입니다. 반복 캡처·초기 후보·샘플 원본 프레임·단계별 상세 README는 로컬에 보존하고 커밋에서는 제외했습니다. Library/Temp/Logs/개인 저장/백업은 포함하지 않습니다. 게임 기능이나 디자인을 추가 수정하지 않고 완료된 결과만 저장했습니다.

## 보존한 구현

| 개선 | 구현 및 대표 자료 |
| --- | --- |
| NEXT GOAL·재화 HUD | GoalUI, RoundedHudPanel 및 MainScene. [진행 HUD](HUD-Pass-1/after-progress-960.png), [큰 재화](HUD-Pass-1/after-large-money-1920.png) |
| 구매 패드 8개 | PurchasePadText 및 MainScene. [미결제](Pad-Pass-2/after-purchase-zero.png), [부분 결제](Pad-Pass-2/after-purchase-partial.png), [MAX](Pad-Pass-2/after-max.png) |
| INPUT/OUTPUT 수량 UI | SortingStatusUI: 역할색 유지, Full 숫자 붉은 강조. [빈 상태](SortingStatus-Pass-3/after-empty-5-960.png), [10개 상태](SortingStatus-Pass-3/after-full-10-960.png) |
| 로우폴리 컨베이어 | MainScene SortingVisualRoot, URP 재질 5개. [외형](SortingVisual-Pass-4A/after-one-box-960.png) |
| 입출고 플랫폼 | InputVisualRoot / OutputVisualRoot: 낮은 회청색 플랫폼과 청록/금색 포인트, 장식 물리 컴포넌트 없음. [입고 빈 상태](InputVisual-Pass-5A/after-empty-960.png), [입고 10개](InputVisual-Pass-5A/after-full-10-960.png), [출고](OutputPlatform-Signs/after-empty-960.png) |
| 시설 표지판 | 중앙 앞쪽 안내판, 고정 X=10°, 두 Billboard만 off. [Play 시작](SignAngle-2_5D/after-play-entry-960.png), [카메라 이동](SignAngle-2_5D/after-full-10-camera-left-960.png) |
| 표지판 가로선 | 받침 SignStem만 뒤로 0.05 이동. TMP·글자·슬래시·표지판 Transform은 보존. [전후 확대](SignLine-Fix/comparison-detail.png) |
| 컨베이어 상자 이동 | SortingStation 및 ConveyorBoxMotion. 현재 상자만 X=-0.55→0.55, Y=2.7/Z=5. 시작 시 분류 시간 확정, 코루틴 yield와 같은 진행도로 이동/완료. [왼쪽](ConveyorAnimation-Pass/left-960.png), [중앙](ConveyorAnimation-Pass/center-960.png), [오른쪽](ConveyorAnimation-Pass/right-960.png), [파란 출력](ConveyorAnimation-Pass/sorted-output-960.png) |

표지판 최종 위치는 INPUT (-3,0.65,1.7), OUTPUT (3.5,0.65,2.7), Scale 0.55, 회전 (10,0,0). 플랫폼·Anchor·상자 크기·간격·카메라·구매/저장 규칙은 유지했습니다.

## 검증 결과

Unity 6000.3.10f1의 프로젝트 내부 격리 복제본에서 실제 Play Mode 및 기존 Editor 회귀 검사를 실행했습니다. 테스트 저장은 Library 아래 별도 경로만 사용했습니다.

- 1920×1080 / 960×540에서 빈 상태·5/10개 적재·CameraFollow 이동·직원/플레이어 작업을 확인했습니다. 커밋에는 대표 자료를 선별했습니다.
- 컨베이어 Lv.1~4 실제 측정: **2.0002 / 1.6003 / 1.2002 / 0.8002초**. [수치](ConveyorAnimation-Pass/timing-results.json)
- 분류 도중 업그레이드는 다음 상자부터 적용. pause/resume, 분류대·상자 비활성화/재활성화, 현재 상자 파괴 후 다음 코루틴 소유권, 연속 분류, OUTPUT Full 대기/회수 후 재개 통과.
- 실제 애니메이션 중 플레이어 Trigger 전달과 양쪽 직원 작업 확인. [동시 작업](ConveyorAnimation-Pass/live-workers-player-960.png)
- 기존 입력 1~10 배치·재정렬, 출력 두 열, 확장 5→10, Goal·구매 패드·부분 결제 및 Save v3 JSON roundtrip 통과.
- ParcelBalanceRegressionChecks **PASS 99 / FAIL 0**. 직원 1/2/3개 운반, 픽업 간격·포화 대기/전달·출고 보상 Play 검사 통과. [최종 검증 로그](ConveyorAnimation-Pass/validation-results.txt), [검증 코드](ConveyorAnimation-Pass/ConveyorAudit.cs)
- 기존 다른 자산 보존 결과는 각 단계의 preservation-check.json에 기록했습니다. 신규 Unity 에셋·폴더에 대응하는 meta와 새 Scene GUID 참조를 중간 커밋 전 확인했습니다.

[Play 샘플 GIF](ConveyorAnimation-Pass/play-sampled.gif)는 실제 Play 캡처 11장을 0.2초 간격으로 이어 만든 미리보기이며 연속 녹화나 정밀 시간 측정 자료는 아닙니다.

## 관찰 범위와 알려진 사항

- 플레이어가 OUTPUT 안내판 바로 앞에 서면 글씨가 일시적으로 가려집니다. 일반 3D 깊이 처리를 유지합니다.
- 동시 작업 캡처의 바닥 파란 상자 1개는 OUTPUT 포화/회수 검사에서 TestHolder로 옮긴 별도 보관 상자입니다. 벨트에서 떨어진 상자가 아닙니다.
- 정적 상태는 실제 프리팹/API로 fixture를 구성하고 분류를 일시 정지했습니다. 이동 검사는 기존 PlayerMovement에 입력을 주입해 실제 Rigidbody/CameraFollow로 수행했습니다. 수동 키보드 전수 플레이 검사는 아닙니다.
- HUD 포함 캡처를 위해 테스트 Canvas만 ScreenSpaceCamera로 전환했습니다. 원본 카메라/Canvas 설정은 보존했습니다.
- Save v3는 기존처럼 이동 중 상자/큐 진행도를 저장하지 않습니다. 기존 구매·능력·재화 복원 구조를 유지했습니다.
