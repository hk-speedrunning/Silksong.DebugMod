using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace DebugMod.UI.Canvas;

public class CanvasButton : CanvasImage
{
    public static int TextMargin => UICommon.ScaleWidth(4);

    internal static CanvasBorder hoverBorder;

    internal static void BuildHoverBorder()
    {
        hoverBorder = new CanvasBorder("HoverBorder");
        hoverBorder.Size = new Vector2(1, 1);
        hoverBorder.Color = UICommon.accentColor;
        hoverBorder.ActiveSelf = false;
        hoverBorder.OnUpdate += () =>
        {
            if (hoverBorder.Parent == null || !hoverBorder.Parent.ActiveInHierarchy)
            {
                hoverBorder.ActiveSelf = false;
            }
        };
        hoverBorder.DontDestroy = true;
        hoverBorder.Build();
    }

    private CanvasText text;
    private bool buttonHeld;
    private bool toggled;
    private bool useHoverBorder = true;

    public CanvasText Text => text;

    public bool Toggled
    {
        get => toggled;
        set
        {
            if (toggled != value)
            {
                toggled = value;
                UpdateToggled();
            }
        }
    }

    public event Action OnClicked;
    public event Action OnReleased;

    public Func<bool> ShowHoverBorder { get; set; } = () => true;

    protected override bool Interactable => true;

    public CanvasButton(string name) : base(name)
    {
        SetImage(UICommon.panelBG);
        AddBorder();

        text = new CanvasText("ButtonText");
        text.Parent = this;
        text.Alignment = TextAnchor.MiddleCenter;
    }

    public CanvasTextField SetTextField()
    {
        CanvasTextField textField = new("ButtonTextField");
        textField.Parent = this;
        textField.Size = Size;
        textField.Alignment = TextAnchor.MiddleCenter;
        text = textField;
        return textField;
    }

    public void RemoveText()
    {
        text = null;
    }

    public void RemoveHoverBorder()
    {
        useHoverBorder = false;
    }

    public void ImageOnly(Texture2D tex, Rect subSprite = default)
    {
        SetImage(tex, subSprite);
        RemoveText();
        RemoveBorder();
        RemoveHoverBorder();
    }

    protected override IEnumerable<CanvasNode> ChildList()
    {
        foreach (CanvasNode child in base.ChildList())
        {
            yield return child;
        }

        if (hoverBorder?.Parent == this) yield return hoverBorder;
        if (text != null) yield return text;
    }

    protected override void OnUpdateSize()
    {
        RepositionText();
        base.OnUpdateSize();
    }

    private void RepositionText()
    {
        if (text == null) return;

        if (text.Alignment == TextAnchor.MiddleCenter)
        {
            text.LocalPosition = Vector2.zero;
            text.Size = Size;
        }
        else
        {
            // Give some space between the text and the button border
            text.LocalPosition = new Vector2(TextMargin, TextMargin);
            text.Size = Size - text.LocalPosition * 2;
        }
    }

    public override void Build()
    {
        RepositionText();

        base.Build();

        AddEventTrigger(EventTriggerType.PointerDown, _ =>
        {
            if (IsMouseOver()) // Event system does not consider the clip rect
            {
                buttonHeld = true;
                OnClicked?.Invoke();
            }
        });

        AddEventTrigger(EventTriggerType.PointerUp, _ =>
        {
            if (buttonHeld)
            {
                buttonHeld = false;
                OnReleased?.Invoke();
            }
        });

        if (useHoverBorder)
        {
            AddEventTrigger(EventTriggerType.PointerEnter, _ =>
            {
                hoverBorder.Parent = this;
                hoverBorder.Size = Size;
                hoverBorder.ActiveSelf = IsMouseOver() && ShowHoverBorder();

                GameObject sibling = Border != null ? Border.GameObject : GameObject;
                hoverBorder.GameObject.transform.SetSiblingIndex(sibling.transform.GetSiblingIndex() + 1);

                OnUpdate += UpdateHoverBorder;
            });
            AddEventTrigger(EventTriggerType.PointerExit, _ =>
            {
                if (hoverBorder.Parent == this)
                {
                    hoverBorder.ActiveSelf = false;
                }

                OnUpdate -= UpdateHoverBorder;
            });
        }
    }

    private void UpdateToggled()
    {
        SetImage(toggled ? UICommon.panelStrongBG : UICommon.panelBG);
    }

    private void UpdateHoverBorder()
    {
        if (hoverBorder.Parent == this)
        {
            hoverBorder.ActiveSelf = IsMouseOver() && ShowHoverBorder();
        }
    }
}
