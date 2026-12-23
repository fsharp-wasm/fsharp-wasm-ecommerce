namespace Storefront

open FSharp.Math
open FSharp.Graphics.Core
open FSharp.Graphics.Scene
open FSharp.Graphics.SceneDsl
open Commerce

/// The pictures of the products, drawn from what is chosen: the shop has no photographs, and a picture that is made of the configuration shows what was chosen better than one that was taken (the wood, the
/// width, the legs, the finish).  A product it does not know is a plain block.
module Picture =

    let private wood (value: string) : Color =
        match value with
        | "walnut" -> rgba 92 58 41 255
        | "ash" -> rgba 221 205 170 255
        | _ -> rgba 196 154 98 255

    let private seat (value: string) : Color =
        match value with
        | "wool" -> rgba 118 135 156 255
        | "leather" -> rgba 120 62 40 255
        | _ -> wood "oak"

    let private chosen (c: Configuration) (name: string) (fallback: string) : string = Map.tryFind name c |> Option.defaultValue fallback

    /// A dining table in front view, `w` by `h`: the top as wide as the width that is chosen, in the wood, with a gloss when it is lacquered; two straight legs, or folding legs with a bar.
    let private table (c: Configuration) (w: float32) (h: float32) : Scene =
        let top = wood (chosen c "wood" "oak")
        let leg = Color.withAlpha 1.0f (rgba 60 48 40 255)
        let scale = (match chosen c "width" "160" with "200" -> 1.0f | "180" -> 0.88f | _ -> 0.76f)
        let tw = w * 0.86f * scale
        let x0 = (w - tw) * 0.5f
        let topY = h * 0.30f
        let topH = h * 0.09f
        let legH = h * 0.52f
        let legW = w * 0.035f
        let legs =
            match chosen c "legs" "straight" with
            | "folding" ->
                [ for x in [ x0 + tw * 0.12f; x0 + tw * 0.88f - legW ] do
                    yield rectangle { bounds x (topY + topH) legW legH; radius 2.0f; fill leg }
                    yield rectangle { bounds (x - legW * 0.8f) (topY + topH + legH * 0.55f) (legW * 2.6f) (legW * 0.5f); radius 2.0f; fill leg }
                  yield rectangle { bounds (x0 + tw * 0.12f) (topY + topH + legH * 0.55f) (tw * 0.76f) (legW * 0.4f); radius 2.0f; fill leg } ]
            | _ ->
                [ for x in [ x0 + tw * 0.08f; x0 + tw * 0.92f - legW ] -> rectangle { bounds x (topY + topH) legW legH; radius 2.0f; fill leg } ]
        let gloss =
            if chosen c "finish" "oil" = "lacquer" then [ rectangle { bounds (x0 + tw * 0.06f) (topY + topH * 0.18f) (tw * 0.5f) (topH * 0.22f); radius 3.0f; fill (rgba 255 255 255 90) } ] else []
        Group
            [ rectangle { bounds 0.0f (h * 0.93f) w (h * 0.02f); radius 2.0f; fill (rgba 0 0 0 40) }
              Group legs
              rectangle { bounds x0 topY tw topH; radius 4.0f; fill top; shadow 0 6 14 (rgba 0 0 0 70) }
              Group gloss ]

    /// A chair in side view: the seat in its material, the back and the four legs in the wood.
    let private chair (c: Configuration) (w: float32) (h: float32) : Scene =
        let frame = wood (chosen c "wood" "oak")
        let cushion = seat (chosen c "seat" "wood")
        let cw = w * 0.38f
        let x0 = (w - cw) * 0.5f
        let seatY = h * 0.50f
        let t = w * 0.03f
        Group
            [ rectangle { bounds (x0 - cw * 0.1f) (h * 0.93f) (cw * 1.2f) (h * 0.02f); radius 2.0f; fill (rgba 0 0 0 40) }
              rectangle { bounds x0 (h * 0.14f) t (seatY - h * 0.14f); radius 2.0f; fill frame }
              rectangle { bounds x0 (h * 0.14f) (cw * 0.55f) (h * 0.05f); radius 3.0f; fill frame }
              rectangle { bounds (x0 + t) (seatY + h * 0.08f) t (h * 0.34f); radius 2.0f; fill frame }
              rectangle { bounds (x0 + cw - t) (seatY + h * 0.08f) t (h * 0.34f); radius 2.0f; fill frame }
              rectangle { bounds x0 seatY cw (h * 0.08f); radius 4.0f; fill cushion; shadow 0 4 10 (rgba 0 0 0 60) } ]

    /// The picture of a configuration in a box of `w` by `h`.
    let view (p: Product) (c: Configuration) (w: float32) (h: float32) : Scene =
        match p.Id with
        | "TBL" -> table c w h
        | "CHR" -> chair c w h
        | _ -> rectangle { bounds (w * 0.2f) (h * 0.2f) (w * 0.6f) (h * 0.6f); radius 8.0f; fill (rgba 150 150 150 255) }
