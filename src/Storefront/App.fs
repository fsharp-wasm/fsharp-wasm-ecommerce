namespace Storefront

open FSharp.Math
open FSharp.Graphics.Core
open FSharp.Graphics.Scene
open FSharp.Gui

/// The storefront as a program for a host: the host gives the catalogue and the clipboard (`Env`), the window's own messages are `Gui`, and a window of another size is told to the model.
module App =

    let theme (size: Vec2) (_: Model) : Theme = if size.X < 760.0f then Theme.touch Theme.light else Theme.light

    let program (env: Env) : Program<Model, Msg> =
        { Update = Model.update env
          Lift = Gui
          Unlift = (function Gui u -> Some u | _ -> None)
          Focus = Model.focusRequest
          Theme = theme
          Fit = (fun size m -> if size.X = m.Window.X && size.Y = m.Window.Y then None else Some(Fit size))
          View = fun ui size m -> View.view ui env m size }

    /// A host that runs the storefront on a canvas.
    let start (text: ITextEngine) (env: Env) (clock: unit -> float) : Host<Model, Msg> = Host(text, program env, Model.init env, clock)

    /// The catalogue of the demo: the furniture of `Commerce.Demo`, sold in Germany.
    let demo : Env =
        { Products = Commerce.Demo.products
          Promotions = Commerce.Demo.promotions
          Tax = Commerce.Demo.germany
          Shipping = Commerce.Demo.shippingDe
          History = Commerce.Demo.history 120
          Download = (fun _ _ -> ())
          Copy = ignore
          Paste = ignore }
