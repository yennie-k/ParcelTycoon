# 플레이어 운반 높이 / 다리 가림 개선

최종 CarryPoint 로컬 좌표는 **(0, 1.25, 0.85)**다. 기존 (0, 0.93, 0.97)에서 Y +0.32, Z -0.12만 조정했다. 직원 운반점은 보존했다.

## 선택 이유와 팔 자세

Y=1.15/1.25, Z=0.97 후보를 실제 Play Mode로 비교했다. 높이만 바꾸면 카메라 방향 이동에서 신발 노출이 여전히 작아 최종 Z를 0.85로 줄였다. 아래쪽 이동에서 다리 아랫부분과 신발이 보이도록 개선했으며, 얼굴과 몸통 대부분은 여전히 상자에 가려진다. 960×540에서는 노출 영역이 작으며 전체 캐릭터가 드러나는 변경은 아니다.

양팔 합성 X 회전은 -128°에서 -155°로 조정했다. 운반 자세 Pivot을 위로 0.169, 앞으로 0.07, 몸통 안쪽으로 각각 0.12 이동시켜 어깨 연결과 받침 위치를 맞췄다. 원래 팔 도형·길이·크기는 그대로다. 이 시각적 위치 보정도 기존 0.2초 SmoothStep blend를 사용하며, 빈손이면 원래 위치와 회전으로 돌아간다. 다리 걷기 및 직원 애니메이션 코드는 바꾸지 않았다.

Player Y=1에서 첫 상자 바닥은 Y=1.43→1.75다. 팔 끝은 약 Y=1.75, 로컬 Z=0.32로 첫 상자 뒤쪽 아래(Z=0.35)에 가까이 놓인다. 상자 크기와 적재 간격 1.05, 부모 관계 및 원본 상자 수는 그대로다.

## 수정 파일

- Assets/_Project/Scenes/MainScene.unity: 플레이어 CarryPoint 위치, 플레이어 forwardPitch만 변경
- Assets/_Project/Scripts/Player/PlayerCarryVisual.cs: 운반 자세의 시각적 위치 블렌딩과 기본 팔 각도
- Docs/UI/CharacterCarry-Height/: 이번 자료만 추가

## Play Mode 검증과 캡처

Unity 6000.3.10f1의 격리 프로젝트에서 실제 MainScene, Rigidbody 이동/회전, CameraFollow를 실행했다. 방향 입력을 기존 FixedUpdate에 주입하는 자동 검사다. 1920×1080 및 960×540의 실제 Main Camera 렌더를 RenderTexture로 캡처했다. Editor Game View 창 자체의 스크린샷은 아니다. 측면 이미지만 테스트용 보조 카메라를 사용했다. 원본 카메라/Canvas 에셋을 수정하지 않았다.

- 1·3·4·5개 운반 각각 위/아래/좌/우 이동 확인: `carry-{개수}-dir-{X}-{Y}-{해상도}.png`
- 아래쪽 이동은 `dir-0--1`, 위쪽은 `dir-0-1`, 왼쪽은 `dir--1-0`, 오른쪽은 `dir-1-0`
- 빈손 걷기, 운반 팔 유지, 정지, 실제 SortingZone 및 DeliveryZone 물리 Trigger 진입, 내려놓기 후 자세 복귀 확인
- 운반량·적재 간격·부모·상태·Collider 비활성 규칙 검사
- 머리·안전모·몸통·다리와 상자의 bounds 비겹침 검사
- 일시정지와 재개 검사
- 입고/출고의 낮은 플랫폼 접근에서 상자 바닥이 기존보다 0.32 높아져 여유 증가

높은 컨베이어와 밀착할 때 기존 운반 Collider 비활성에 따른 관통 가능성은 유지된다. 상자 바닥을 올리고 전방 돌출을 줄였으므로 기존보다 벨트 아래로 들어가는 깊이 및 전방 범위는 줄었다. 모든 임의 경로의 장애물 회피 기능은 추가하지 않았다. 이번 검사는 입고/출고 접근과 기존 전달 경로 중심이다.

결과: [play-results.txt](play-results.txt). 실행 검사 원본 사본은 `Validation.cs.txt`다. 기존 이동/AI/분류/구매/Save v3 코드는 바이트 보존으로 확인했다. 이 작업에서 구매·저장 전체 회귀를 새로 실행하지는 않았다. 이전 실행 결과는 보존된 `../CharacterCarry-Pass-1D/`에 있다. 개인 저장 데이터는 사용하지 않고 Library 아래 테스트 저장 위치를 사용했다.

## 비교 이미지

[기존 Y0.93 아래쪽](candidate-down-0.93-960.png) / [높이만 Y1.15](candidate-down-1.15-960.png) / [높이만 Y1.25](candidate-down-1.25-960.png)

[최종 1개 아래쪽](carry-1-dir-0--1-960.png) / [3개](carry-3-dir-0--1-960.png) / [4개](carry-4-dir-0--1-960.png) / [5개](carry-5-dir-0--1-960.png)

[최종 측면 받침](after-side.png) / [실제 입고 전달](input-real-transfer-960.png) / [실제 출고 전달](delivery-real-unload-960.png)

같은 이름의 -1920.png가 1920×1080 비교 자료다. 후보 비교는 Z0.97이며 최종 캡처는 Z0.85다.

## 보존

작업 전 기존 Assets/_Project, ProjectSettings, Docs/UI의 파일별 SHA-256을 기록했다. 이번 두 파일 외 기존 파일의 변경/누락이 없는지 `preservation.json`으로 확인했다. 기존 미커밋 작업과 미추적 검증 자료를 삭제하거나 Stage하지 않았다. 브랜치 codex/ui-visual-pass-1, HEAD e9449aab 유지. Commit/Push 없음. 백업 ParcelTycoon 폴더는 수정하지 않았다.
