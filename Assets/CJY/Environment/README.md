# CJY TinyWorld 자연 배경

대상 씬: `Assets/CJY/TinyWorld.unity`. 모델, 텍스처, 머터리얼, 셰이더와 편집 도구는 이 Environment 폴더에 있습니다.

Quaternius Ultimate Nature Pack의 원본 FBX를 재사용합니다. FBX 방향 보정을 메시에 반영한 뒤 원래 배치 크기에 맞춥니다. 지형 높이·메시 정점·삼각형·변환·해안 충돌 메시와 WorldMap 원본 데이터는 변경하지 않으며, 적용 전후 해시가 일치해야 저장합니다. 건물·랜드마크·카메라 설정은 원본을 유지합니다.

물은 원래 TinyWorld/Sea의 수면·깊이맵·해안 포말·투명도·움직임을 CJY 전용 셰이더 OriginalCartoonSea로 복원했고, 얕은 물과 깊은 물의 색감만 소폭 조정했습니다. 반복 타원 무늬나 추가 수면 변형은 적용하지 않습니다.

재적용: Unity 메뉴 `CJY > Nature > Apply low-poly background to TinyWorld`. 기존 씬을 저장하고 실행하세요.

되돌리기: Unity에서 다른 씬을 연 뒤 `Backup/TinyWorld.before-nature.unity.txt` 내용을 `Assets/CJY/TinyWorld.unity`에 복사하면 최초 적용 전 씬으로 돌아갑니다. 원래 .meta 파일은 유지하세요. 복원 후 Environment 폴더를 제거해도 기존 게임 에셋은 영향을 받지 않습니다.

참고: https://ameye.dev/notes/stylized-water-shader/ — 깊이에 따른 색, 카툰 포말과 간단한 수면 움직임의 개념을 참고했습니다.
