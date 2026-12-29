# 머지 충돌 줄이기 (팀 공통)

## 1. Smart Merge 켜기 (한 사람당 한 번, 1분)

저장소의 `.gitattributes`가 씬(`.unity`)·프리팹(`.prefab`)·에셋(`.asset`)·`.meta` 충돌을
유니티의 **UnityYAMLMerge**로 풀도록 정해 두었어요. 실행 파일 위치는 컴퓨터마다 달라서
각자 아래 설정을 한 번만 해 주면 돼요. 설정을 안 해도 깨지진 않고, 예전처럼 git 기본 병합이 쓰여요.

이 프로젝트 유니티 버전: **6000.7.1f1** (`ProjectSettings/ProjectVersion.txt`)

### 1-1. UnityYAMLMerge.exe 찾기

Unity Hub 기본 설치 경로라면 여기 있어요.

```
C:\Program Files\Unity\Hub\Editor\6000.7.1f1\Editor\Data\Tools\UnityYAMLMerge.exe
```

다른 곳에 설치했다면 Unity Hub → **Installs** → 6000.7.1f1 옆 톱니바퀴 → **Show in Explorer**를 누르고,
열린 폴더 안의 `Editor\Data\Tools\UnityYAMLMerge.exe`를 쓰면 돼요.

### 1-2. git 설정 (Git Bash 또는 PowerShell, 아무 폴더에서)

경로가 기본 경로와 다르면 따옴표 안 경로만 바꾸세요. 슬래시는 `/`로 써요.

```
git config --global merge.unityyamlmerge.name "Unity SmartMerge"
git config --global merge.unityyamlmerge.driver "'C:/Program Files/Unity/Hub/Editor/6000.7.1f1/Editor/Data/Tools/UnityYAMLMerge.exe' merge -h -p --force %O %B %A %A"
git config --global merge.unityyamlmerge.recursive binary
```

확인:

```
git config --global --get merge.unityyamlmerge.driver
```

`--global`로 넣었기 때문에 GitHub Desktop, Fork, SourceTree, Rider, VS Code에서도 그대로 적용돼요
(이 프로그램들은 모두 내 컴퓨터의 git 전역 설정을 읽어요). 따로 GUI에서 켤 메뉴는 없어요.

유니티 버전을 바꾸면 경로의 `6000.7.1f1` 부분도 새 버전으로 바꿔서 두 번째 줄을 다시 실행하세요.

### 1-3. 잘 되는지 보는 법

충돌이 났을 때 터미널에 `Conflicts:` 대신 Smart Merge가 돌았다는 메시지가 나오거나,
씬 파일에 `<<<<<<<` 표시 없이 합쳐지면 된 거예요. Smart Merge도 못 푸는 진짜 충돌(같은 값을 둘이 다르게 바꿈)은
예전처럼 충돌로 남아요. 그때는 씬 파일을 손으로 고치지 말고 한 사람 것을 고르세요:

```
git checkout --ours   -- Assets/RYU/Scenes/Main.unity   # 내 것
git checkout --theirs -- Assets/RYU/Scenes/Main.unity   # 상대 것
```

## 2. 꼭 지킬 것

- **`.meta` 파일은 항상 같이 커밋해요.** 새 파일·폴더를 만들면 `.meta`가 같이 생기는데, 빠지면 다른 사람 컴퓨터에서 참조가 다 끊겨요(Missing).
- **작업 시작 전에 main을 먼저 합쳐요.** `git fetch` 후 `git merge origin/main`을 하고 시작하면 충돌이 작을 때 풀려요.
- **Main.unity를 크게 고칠 땐 팀에 먼저 말해요.** 지역 내용은 아래 프리팹 안에서 고치면 씬 파일을 덜 건드려요.
- 씬을 열기만 하고 안 고쳤는데 Main.unity가 바뀌었다고 나오면, 커밋하지 말고 되돌려요: `git checkout -- Assets/RYU/Scenes/Main.unity`

## 3. 씬을 프리팹으로 나누기

자주 부딪히는 곳은 `Main.unity` 안의 **Wilds**(지역별 야생 달팽이 구역·레벨), **Field/Marks**, **Field/Lands**,
**Field/Mushroom Village**, **Player** 쪽이에요. 이런 덩어리를 각자 프리팹으로 빼 두면,
그 안을 고칠 때 Main.unity 대신 그 프리팹 파일만 바뀌어서 서로 덜 부딪혀요.

### 분리 현황

이미 나눈 것 (Main.unity 안에는 프리팹 인스턴스만 남아 있어요):

| 씬 안 위치 | 프리팹 파일 |
|---|---|
| Wilds (야생 구역·레벨·수호 달팽이) | `Assets/RYU/Prefabs/World/Wilds.prefab` |
| Field/Marks | `Assets/RYU/Prefabs/World/Field Marks.prefab` |
| Field/Mushroom Village | `Assets/RYU/Prefabs/World/Field Mushroom Village.prefab` |

이 안을 고칠 땐 Hierarchy에서 해당 오브젝트를 선택하고 Inspector 위쪽 **Open**(또는 Project 창에서 프리팹 더블클릭)으로
프리팹 편집 모드에 들어가서 고친 뒤 저장하세요. 씬에서 바로 고치면 Main.unity에 오버라이드로 남아서 다시 부딪혀요.
씬에서 고쳤다면 Inspector의 **Overrides → Apply All**로 프리팹에 넣어 주세요.

### 유니티에서 직접 나누면 되는 것 (1분)

아래는 씬 안 다른 오브젝트와 서로 참조하고 있어서 파일을 손으로 고치면 위험해서 남겨 뒀어요.
유니티 에디터에서 하면 참조를 알아서 지켜 줘요.

- **Player** (`Player/Pivot`이 자주 부딪혀요. GameManager·Main Camera와 서로 참조)
- **Field/Lands** (맨 위 프리팹 인스턴스 하나가 Lands 안을 참조)

순서:

1. 팀원 모두 커밋·푸시한 뒤, main을 받은 상태에서 Main.unity를 열어요.
2. Hierarchy의 **Player**를 Project 창의 `Assets/RYU/Prefabs/World` 폴더로 끌어다 놓고, 물어보면 **Original Prefab**을 골라요.
3. **Field** 안의 **Lands**도 같은 폴더로 끌어다 놓아요. 이름은 `Field Lands`로 바꿔 두면 헷갈리지 않아요.
4. Ctrl+S로 씬을 저장하고, 새 `.prefab`과 `.prefab.meta`, Main.unity를 같이 커밋·푸시해요.

보스(Arena/Boss)는 지금 다른 작업이 진행 중이라 건드리지 않았어요.

### 주의

- 메뉴 **TinyWorld → 메인 씬 다시 만들기**는 CHO 씬을 통째로 복사해서 Main.unity를 새로 만들어요. 누르면 위 분리가 다 풀려요.
- **TinyWorld → 큰 맵 다시 짓기**는 CHO 씬(BigMapTinyWorld)만 바꾸고 Main.unity는 안 건드려요. 새 Field 내용을 Main으로 옮길 땐,
  위 프리팹에 해당하는 부분은 프리팹 편집 모드에서 바꿔 주세요.
