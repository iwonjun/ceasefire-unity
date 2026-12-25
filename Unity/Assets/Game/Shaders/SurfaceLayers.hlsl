// SurfaceArrays.cs가 만든다. 크기(미터), 금속, 도장이 벗겨지는가, 가림막이 줄눈인가
static const float4 SURFACE_LAYERS[28] = {
    float4(4, 0, 1, 0), // 0 Paint
    float4(2, 1, 0, 0), // 1 Steel
    float4(2.5, 1, 0, 0), // 2 Galv
    float4(2.5, 0.15, 0, 0), // 3 Rust
    float4(4, 0, 0, 0), // 4 Conc
    float4(4.8, 0, 0, 0), // 5 Form
    float4(6, 0, 0, 0), // 6 Slab
    float4(4, 0, 0, 0), // 7 Plaster
    float4(2, 0, 1, 0), // 8 Corrug
    float4(4, 0, 1, 0), // 9 Panel
    float4(1, 1, 0, 0), // 10 Tread
    float4(1.92, 0, 0, 1), // 11 Brick
    float4(3.2, 0, 0, 1), // 12 Block
    float4(4, 0, 0, 0), // 13 Asphalt
    float4(2.4, 0, 0, 1), // 14 Paver
    float4(1.6, 0, 0, 1), // 15 Setts
    float4(2.5, 0, 0, 0), // 16 Gravel
    float4(5, 0, 0, 0), // 17 Earth
    float4(5, 0, 0, 0), // 18 Sand
    float4(7, 0, 0, 0), // 19 Rock
    float4(5, 0, 0, 0), // 20 Snow
    float4(4, 0, 0, 0), // 21 Roof
    float4(2.4, 0, 0, 0), // 22 Wood
    float4(1.2, 0, 0, 0), // 23 Canvas
    float4(1, 0, 0, 0), // 24 Rubber
    float4(3, 0, 0, 0), // 25 Glass
    float4(2, 0, 0, 0), // 26 Needle
    float4(3, 0, 2, 0), // 27 Lane
};
