# 섬 모래사장 낚시터

## 배경
- Unity 프로젝트의 Island Pack Lite 데모 씬에 있는 메시를 옮겨, 그 섬에서 낚시하게 한다.

## 결정
- 장소는 Demo Scene 1 섬의 모래사장 물가다. 처음에는 선착장 끝이었지만, 화면 앞을 가려 선착장을 없앴다. Demo Scene 2는 전시용 배치라 씬으로 옮기지 않았다. 두 씬의 메시는 모두 가져온 36개 안에 있다.
- 에셋과 `scenes/island.tscn`, `scenes/backdrop.tscn`은 프로젝트에 넣었다. 코드와 `fishing.tscn` 변경은 [코드 문서](../code/island-fishing.md)를 보고 직접 적용한다.
- 배율은 0.38이다. 캐릭터 키가 약 1.8m가 된다.
- 던지기 코드가 원점에서 -Z로 던지므로 바다 쪽을 -Z에 맞추고 물가가 원점에서 약 2m 앞에 오도록 섬을 옮겼다.
- Unity는 왼손 좌표라서 위치의 x와 회전의 y·z 부호를 뒤집어 옮겼다.
- 옮기지 않은 것: 바닥판(FFT 바다가 대신함), Unity 카메라·조명·볼륨, 선착장과 그 위의 소품(낚시꾼과 소지품, 의자, 양동이, 물고기). 배치 65개 중 55개가 남았다.
- 시장, 통, 생선 통은 플레이어가 서는 자리와 겹쳐 원본보다 1.6m 뒤로 물렸다.
- 앞바다의 초록 언덕은 섬과 그림체가 맞지 않아 물속 언덕까지 모두 없앴다. 대신 같은 팩의 섬과 야자수로 먼 해안을 만들었다(`scenes/backdrop.tscn`).
- 화면은 사용자가 보내준 해변 낚시 게임을 참고했다. 왼쪽 앞 야자수, 오른쪽 해안과 선착장, 수평선의 야자수 섬, 완만한 모래 바닥이다. 메뉴와 버튼 같은 UI는 옮기지 않았다.
- 카메라만 뒤로 옮기면 낚싯대가 공중에 떠 보여, 손잡이와 함께(`Stand`) 옮겼다.

## 라이선스
- [Island Pack Lite](https://assetstore.unity.com/packages/3d/environments/island-pack-lite-313881)는 Standard Unity Asset Store EULA다. Unity는 EULA를 지키면 [다른 엔진에서도 쓸 수 있다](https://support.unity.com/hc/en-us/articles/34387186019988-Can-I-use-assets-from-the-Asset-Store-with-other-engines)고 안내한다.
- 원본 파일 재배포는 금지다. 이 저장소는 공개이므로 FBX와 텍스처는 `.gitignore`로 막고, 가져오기 설정(`.import`)만 커밋한다.

## 새로 클론했을 때
1. Unity 프로젝트의 `Assets/Shawk Studios/Island Pack Lite`에서 `Models`의 FBX 36개와 `Textures/T_Atlas.png`를 `assets/island_pack_lite/`에 복사한다.
2. Godot으로 프로젝트를 연다. 재질은 `.import` 설정이 `assets/island_material.tres`로 연결한다.

## 검증
- 섬 배치와 물가를 화면으로 확인했다. Unity 에디터에서 원본 씬을 열어 나란히 비교하지는 않았다.
- 최소 거리(약 4m)와 최대 거리(약 16m)로 던져 입질, 릴링, 낚기까지 진행했다. 찌는 물가 바로 앞까지 끌려온다.

## 남은 일
- 캐릭터는 정지 자세다. 팩에 사람 애니메이션이 없다.
