# 실제 달팽이 8종: 둥근 스타일 2차 정적 모델

실존 종의 대표적인 껍데기 형태, 색, 촉수와 부속 기관을 참고해 직접 만든 스타일화 메시다. 기존 `Docs/Concepts/SnailVariants-v1.png`의 속성 장식 시안과는 다른 모델이다. 해부학적 복원이나 표본 스캔은 아니며, 작은 게임 캐릭터에 맞춰 형태와 무늬를 단순화했다. 이미지나 외부 3D 에셋을 모델에 복사하지 않았다.

처음 첨부된 회색 모델의 둥근 몸, 짧은 더듬이, 작은 점 눈과 얇은 입을 기준으로 비율을 수정했다. 육상형 6종은 몸·머리·더듬이를 하나의 연속 표면으로 만들고, 껍데기 밑부분을 몸 안에 묻었다. 크게 드러났던 검은 입구와 별도 테두리는 없앴다. 얼굴과 짧은 더듬이는 공통 캐릭터 표현이며 실제 눈과 촉수의 위치·비율을 재현한 것이 아니다. 바다나비의 날개와 보라고둥의 거품 아래로 매달리는 자세는 유지했다.

## 파일과 사용

- 각 종 폴더의 `.prefab`을 씬으로 드래그하거나 `SpeciesData`의 `model` 칸에 넣는다.
- `.obj`와 `.mtl`은 다른 모델링 프로그램에서도 열 수 있다. OBJ에는 정점·면·노멀이 있고, 색과 무늬는 MTL의 단색 재질 구분으로 표현했다. UV와 이미지 텍스처는 없다.
- 프리팹은 `Universal Render Pipeline/Lit` 셰이더와 종별 `.mat`을 사용한다. 낮은 광택과 부드러운 명암으로 둥근 형태를 표현한다. 외부 프로젝트에는 URP 또는 재질 변환이 필요하다.
- Unity 기준 위는 +Y, 앞은 +Z, 바닥이 원점이다. 프리팹 루트의 스케일은 1, 모델 자식의 스케일은 0.85다.
- 모두 정적 모델이다. 본, 리깅, 애니메이션, 콜라이더와 종별 능력은 없다.
- 게임 데이터와 기존 생물 모델 연결은 변경하지 않았다. 8종의 선정과 속성 대응은 기획서의 ★ 후보를 이용한 작업안이다.
- `RealSnails-rounded-unity-preview.png`는 수정한 프리팹을 Unity 임시 프리뷰 씬에서 렌더한 결과다.
- `RealSnails-rounded-preview.png`는 같은 OBJ 메시를 소프트웨어 렌더러로 그린 종명 포함 미리보기다. 두 이미지 모두 AI 참고 이미지가 아닌 실제 메시 렌더다. `RealSnails-preview.png`는 비교용 이전 버전 이미지다.

## 종과 참고 자료

미리보기는 위쪽 왼쪽부터 1~4, 아래쪽 왼쪽부터 5~8 순서다. 한국어 이름 중 일부는 기획서에서 붙인 게임용 이름이다.

| 순서 | 게임용 이름 | 모델 폴더 / 학명 | 반영한 특징과 출처 |
|---|---|---|---|
| 1 | 화산달팽이 | `Chrysomallon_squamiferum` | Kairei의 검은 형태를 참고했다. 나선 껍데기와 발 주변 비늘을 표현했고 용암 발광은 넣지 않았다. [Animal Diversity Web](https://animaldiversity.org/accounts/Chrysomallon_squamiferum/), [연구 논문](https://www.nature.com/articles/s41467-020-15522-3) |
| 2 | 사막달팽이 | `Sphincterochila_boissieri` | 흰 석회질의 둥근 껍데기를 참고하고 캐릭터 비율에 맞춰 통통하게 만들었다. 문헌에서 사용하는 종명을 모델 파일명으로 썼으며 이름의 분류학적 취급은 자료에 따라 다르다. [NASA 교육 자료](https://www1.grc.nasa.gov/wp-content/uploads/Bio-mimicry-Robert-Dumitru.pdf), [AnimalBase 속 설명](https://www.animalbase.uni-goettingen.de/zooweb/servlet/AnimalBase/home/genus?id=678) |
| 3 | 청자고둥 | `Conus_textile` | 넓은 뒤쪽 어깨에서 앞쪽으로 좁아지는 껍데기와 갈색·흰 삼각 무늬를 단순화했다. 입구는 둥근 몸의 접합부 안에 감췄다. [Australian Museum](https://australian.museum/learn/animals/molluscs/cone-shells-conus/), [SURG 종 설명](https://www.surg.org.au/species/conus-textile-linnaeus-1758/) |
| 4 | 왕우렁이 | `Pomacea_canaliculata` | 둥근 황갈색·올리브색 껍데기, 봉합선, 뒤쪽 발의 뚜껑을 표현했다. 호흡관과 촉수는 짧고 둥글게 줄였다. [USGS](https://nas.er.usgs.gov/Queries/FactSheet.aspx?SpeciesID=980), [동정 자료](https://keys.lucidcentral.org/keys/v3/freshwater_molluscs/key/australian_freshwater_molluscs/Media/Html/entities/pomacea_canaliculata.htm) |
| 5 | 바다나비 | `Limacina_helicina` | 낮은 왼돌이 껍데기와 발에서 변한 두 날개를 표현했다. 껍데기의 투명성은 불투명한 밝은 재질로 단순화했다. 육상 달팽이 얼굴과 눈자루는 붙이지 않았다. [Scripps](https://sio-legacy.ucsd.edu/zooplanktonguide/species/limacina-helicina), [University of Alaska Fairbanks](https://research.cfos.uaf.edu/sewardline/ZoopSpecies/pteropod/Limacina_helicina.html) |
| 6 | 보라고둥 | `Janthina_janthina` | 실제 보라색 껍데기와 위쪽 거품 뗏목, 그 아래에 매달리는 자세를 표현했다. 성체의 눈은 만들지 않았다. 거품은 불투명한 메시다. [Australian Museum](https://australian.museum/learn/animals/molluscs/violet-snail/), [Sunshine Coast Council](https://oursc.com.au/environment/the-interesting-life-of-the-bubble-raft-snail), [부유 자세](https://en.wikipedia.org/wiki/Janthina_janthina) |
| 7 | 휘두름달팽이 | `Karaftohelix_gainesi` | 넓고 낮은 갈색 껍데기를 표현했다. 입구는 몸 안쪽에 감췄다. 껍데기 휘두르기는 행동이므로 별도 무기나 방패를 붙이지 않았다. [연구 논문과 형태 비교](https://pmc.ncbi.nlm.nih.gov/articles/PMC5105203/) |
| 8 | 아프리카왕달팽이 | `Lissachatina_fulica` | 긴 껍데기와 세로 갈색 줄무늬를 표현했다. 껍데기 폭은 통통하게 조정하고 촉수는 짧은 공통 캐릭터 형태로 줄였다. [동정 자료](https://idtools.org/mollusk/index.cfm?entityID=8231&packageID=1178), [Carnegie Museum](https://carnegiemnh.org/mollusks/lissachatina-fulica-2/) |

## 제작과 확인

- 원본 생성: 프로젝트 루트에서 `python Tools/SnailModels/generate_snails.py` 실행. Python, NumPy, SciPy가 필요하다. 생성 폴더의 OBJ·MTL·manifest를 다시 쓴다.
- Unity 임포트: `Tools/SnailModels/import_snails.cs.txt`는 Unity MCP `execute_code`용 메서드 본문이다. 이 폴더 안의 재질과 프리팹을 다시 만든다. 런타임에 생성 코드를 넣을 필요는 없다.
- 렌더: `Tools/SnailModels/preview_snails.cs.txt`는 임시 프리뷰 씬을 사용하고 `finally`에서 정리한다.
- Unity에서 8개 프리팹의 재임포트와 렌더를 확인했다. OBJ의 유효한 삼각형, 단위 노멀과 바닥 원점도 확인했다. 몸·머리·더듬이가 연속된 6종은 몸 표면의 연결성을 검사하고, 각 껍데기 최하단 10개 정점이 모두 몸 안에 들어가는지 독립적인 레이 교차 검사로 확인했다.
- 종당 약 0.9만~2.6만 삼각형이며 자세한 개수는 `manifest.json`에 있다.
- 최종 Unity 콘솔 오류는 0건이었다. 이번 변경은 모델과 재질 검증까지 진행했고 플레이 모드 검증은 하지 않았다.
- 이름 포함 소프트웨어 렌더: `python Tools/SnailModels/render_mesh_preview.py`. 추가로 Numba와 Pillow, 로컬 Windows 글꼴이 필요하다.
