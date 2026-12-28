# GodotOceanWaves

- 원본: https://github.com/2Retr0/GodotOceanWaves (MIT, Ethan Truong)
- 사용한 포크: https://github.com/krautdev/GodotOceanWaves

`compute/`는 포크의 파일이다. `fft_compute.glsl`만 모든 스레드가 `barrier()`에 도달하도록 고쳤다(맵이 1024보다 작을 때 일부 GPU에서 파도가 사라지는 문제). `water.gdshader`는 전역 셰이더 변수를 재질 변수로 바꾸고, 굴절·물결·평면 반사를 추가했다. 굴절 가장자리가 번지지 않도록 깊이 텍스처는 `filter_nearest`로 읽는다.
GDScript로 된 제어 코드는 `scripts/Ocean/`에 C#으로 옮겼다.
