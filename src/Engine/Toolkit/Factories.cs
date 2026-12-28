// Made by a script: the factory and the traits of each built in element.
namespace Star3D.UIElements;
public partial class VisualElement { public class UxmlFactory : UxmlFactory<VisualElement, UxmlTraits> { } public class UxmlTraits : UIElements.UxmlTraits { } }
public partial class BindableElement { public new class UxmlFactory : UxmlFactory<BindableElement, UxmlTraits> { } public new class UxmlTraits : VisualElement.UxmlTraits { } }
public abstract partial class TextElement { public new class UxmlTraits : BindableElement.UxmlTraits { } }
public partial class Label { public new class UxmlFactory : UxmlFactory<Label, UxmlTraits> { } public new class UxmlTraits : TextElement.UxmlTraits { } }
public partial class Button { public new class UxmlFactory : UxmlFactory<Button, UxmlTraits> { } public new class UxmlTraits : TextElement.UxmlTraits { } }
public partial class RepeatButton { public new class UxmlFactory : UxmlFactory<RepeatButton, UxmlTraits> { } public new class UxmlTraits : TextElement.UxmlTraits { } }
public partial class PopupWindow { public new class UxmlFactory : UxmlFactory<PopupWindow, UxmlTraits> { } public new class UxmlTraits : TextElement.UxmlTraits { } }
public partial class TemplateContainer { public new class UxmlFactory : UxmlFactory<TemplateContainer, UxmlTraits> { } public new class UxmlTraits : BindableElement.UxmlTraits { } }
public partial class Box { public new class UxmlFactory : UxmlFactory<Box, UxmlTraits> { } public new class UxmlTraits : VisualElement.UxmlTraits { } }
public partial class Foldout { public new class UxmlFactory : UxmlFactory<Foldout, UxmlTraits> { } public new class UxmlTraits : BindableElement.UxmlTraits { } }
public partial class GroupBox { public new class UxmlFactory : UxmlFactory<GroupBox, UxmlTraits> { } public new class UxmlTraits : BindableElement.UxmlTraits { } }
public partial class HelpBox { public new class UxmlFactory : UxmlFactory<HelpBox, UxmlTraits> { } public new class UxmlTraits : VisualElement.UxmlTraits { } }
public partial class Image { public new class UxmlFactory : UxmlFactory<Image, UxmlTraits> { } public new class UxmlTraits : VisualElement.UxmlTraits { } }
public partial class ListView { public new class UxmlFactory : UxmlFactory<ListView, UxmlTraits> { } public new class UxmlTraits : BindableElement.UxmlTraits { } }
public partial class TreeView { public new class UxmlFactory : UxmlFactory<TreeView, UxmlTraits> { } public new class UxmlTraits : BindableElement.UxmlTraits { } }
public partial class ScrollView { public new class UxmlFactory : UxmlFactory<ScrollView, UxmlTraits> { } public new class UxmlTraits : VisualElement.UxmlTraits { } }
public partial class Scroller { public new class UxmlFactory : UxmlFactory<Scroller, UxmlTraits> { } public new class UxmlTraits : VisualElement.UxmlTraits { } }
public partial class TwoPaneSplitView { public new class UxmlFactory : UxmlFactory<TwoPaneSplitView, UxmlTraits> { } public new class UxmlTraits : VisualElement.UxmlTraits { } }
public partial class ProgressBar { public new class UxmlFactory : UxmlFactory<ProgressBar, UxmlTraits> { } public new class UxmlTraits : BindableElement.UxmlTraits { } }
public partial class Slider { public new class UxmlFactory : UxmlFactory<Slider, UxmlTraits> { } public new class UxmlTraits : BindableElement.UxmlTraits { } }
public partial class SliderInt { public new class UxmlFactory : UxmlFactory<SliderInt, UxmlTraits> { } public new class UxmlTraits : BindableElement.UxmlTraits { } }
public partial class MinMaxSlider { public new class UxmlFactory : UxmlFactory<MinMaxSlider, UxmlTraits> { } public new class UxmlTraits : BindableElement.UxmlTraits { } }
public partial class Toggle { public new class UxmlFactory : UxmlFactory<Toggle, UxmlTraits> { } public new class UxmlTraits : BindableElement.UxmlTraits { } }
public partial class RadioButton { public new class UxmlFactory : UxmlFactory<RadioButton, UxmlTraits> { } public new class UxmlTraits : BindableElement.UxmlTraits { } }
public partial class RadioButtonGroup { public new class UxmlFactory : UxmlFactory<RadioButtonGroup, UxmlTraits> { } public new class UxmlTraits : BindableElement.UxmlTraits { } }
public partial class TextField { public new class UxmlFactory : UxmlFactory<TextField, UxmlTraits> { } public new class UxmlTraits : BindableElement.UxmlTraits { } }
public partial class DropdownField { public new class UxmlFactory : UxmlFactory<DropdownField, UxmlTraits> { } public new class UxmlTraits : BindableElement.UxmlTraits { } }
public partial class IntegerField { public new class UxmlFactory : UxmlFactory<IntegerField, UxmlTraits> { } public new class UxmlTraits : BindableElement.UxmlTraits { } }
public partial class FloatField { public new class UxmlFactory : UxmlFactory<FloatField, UxmlTraits> { } public new class UxmlTraits : BindableElement.UxmlTraits { } }
public partial class EnumField { public new class UxmlFactory : UxmlFactory<EnumField, UxmlTraits> { } public new class UxmlTraits : BindableElement.UxmlTraits { } }
