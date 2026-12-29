An [[Entity]] on a side of a [[Node]] that can be opened and closed. It always blocks one side of its node ([[Entity Shape]]): closed the one it stands on, open the side next to it.

A [[Moving Entity]] that can open doors walks through closed ones too: it stops, opens the door and walks on. That costs a bit more. What is behind a closed door doesn't need to be explored for that.

Code: `Door.cs`
