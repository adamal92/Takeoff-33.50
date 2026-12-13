namespace FireControl

open MetalAbs.SharedServices

module Say =
    let hello name =
        printfn "Hello %s" name

type SayService() =
    interface ISayService with
        member _.Hello(name) = Say.hello name
