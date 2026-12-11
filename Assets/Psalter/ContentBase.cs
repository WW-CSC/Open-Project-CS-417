using UnityEngine;
using System;

[Serializable]
public abstract class ContentBase {}

[Serializable]
public abstract class LeafContentBase : ContentBase {}

[Serializable]
public class LeafInfoContent : LeafContentBase {
    public string title;
    public string subtitle;
    public string mainText;
    public string footerText;
}

[Serializable]
public class LeafGraphicContent : LeafContentBase {
    public Sprite image;
}

[Serializable]
public class FirstLeafContent : LeafContentBase {
    public string title;
    public string mainText;
    public string footerText;
}

[Serializable]
public class FrontCoverContent : ContentBase {
    public string title;
    public string subtitle;
}
