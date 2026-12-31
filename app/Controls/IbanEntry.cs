using FaraBank.NETClient.Library.Controls;
using System.ComponentModel;

namespace FaraBank.NETClient.Application.Controls;

public sealed class IbanEntry : Entry
{
	private readonly Label tail = new() {
		InputTransparent = true,
		FlowDirection = FlowDirection.LeftToRight,
		BackgroundColor = Colors.Transparent,
		HorizontalOptions = LayoutOptions.Start,
		VerticalOptions = LayoutOptions.Start,
		HorizontalTextAlignment = TextAlignment.Start,
		VerticalTextAlignment = TextAlignment.Center,
		LineBreakMode = LineBreakMode.NoWrap,
		MaxLines = 1,
		WidthRequest = 0,
		HeightRequest = 0,
		IsVisible = false,
	};

	private bool formatting;

	private bool watchingParent;

	public IbanEntry() {
		Placeholder = IbanMask.Pattern;
		FlowDirection = FlowDirection.LeftToRight;
		IsSpellCheckEnabled = false;
		IsTextPredictionEnabled = false;
		TextChanged += OnTextChanged;
		SizeChanged += (_, _) => PlaceTail();
		PropertyChanged += OnPropertyChanged;
#if IOS || MACCATALYST
		Loaded += (_, _) => AlignLeft();
		SizeChanged += (_, _) => AlignLeft();
		TextChanged += (_, _) => AlignLeft();
#endif
	}

	protected override void OnParentSet() {
		base.OnParentSet();
		AttachTail();
		if (watchingParent || Parent is not Element layout) {
			return;
		}

		watchingParent = true;
		layout.ParentChanged += (_, _) => AttachTail();
	}

	private void AttachTail() {
		if (tail.Parent != null || Parent?.Parent is not Grid host) {
			return;
		}

		host.Children.Add(tail);
		PlaceTail();
	}

	private void OnTextChanged(object? sender, TextChangedEventArgs e) {
		if (formatting) {
			return;
		}

		var current = e.NewTextValue ?? string.Empty;
		var edit = IbanMask.Apply(e.OldTextValue, current, CursorPosition);
		if (edit.Text == current) {
			ShowTail(edit.Remainder);
			return;
		}

		var previous = e.OldTextValue;
		Dispatcher.Dispatch(() => Apply(previous));
	}

	private void Apply(string? previous) {
		if (formatting) {
			return;
		}

		var current = Text ?? string.Empty;
		var edit = IbanMask.Apply(previous, current, CursorPosition);
		formatting = true;
		try {
			if (edit.Text != current) {
				Text = edit.Text;
				CursorPosition = edit.Cursor;
				SelectionLength = 0;
			}

			ShowTail(edit.Remainder);
		} finally {
			formatting = false;
		}
	}

	private void OnPropertyChanged(object? sender, PropertyChangedEventArgs e) {
		if (e.PropertyName is nameof(FontFamily) or nameof(FontSize) or nameof(PlaceholderColor) or nameof(Text)) {
			ShowTail(IbanMask.Apply(Text, Text, Text?.Length ?? 0).Remainder);
		}
	}

	private void ShowTail(string remainder) {
		var typed = Text ?? string.Empty;
		if (typed.Length == 0 || remainder.Length == 0) {
			tail.IsVisible = false;
			return;
		}

		tail.IsVisible = true;
		tail.FormattedText = new FormattedString {
			Spans = {
				new Span {
					Text = typed,
					TextColor = Colors.Transparent,
					FontFamily = FontFamily,
					FontSize = FontSize,
				},
				new Span {
					Text = remainder,
					TextColor = PlaceholderColor,
					FontFamily = FontFamily,
					FontSize = FontSize,
				},
			},
		};
		PlaceTail();
	}

	private void PlaceTail() {
		if (tail.Parent == null || Width <= 0 || Height <= 0 || Parent is not VisualElement layout) {
			return;
		}

		// A right-to-left host starts from its right edge, but translation is never mirrored.
		var inset = layout.X + X;
		var mirrored = tail.Parent is IVisualElementController host && host.EffectiveFlowDirection.HasFlag(EffectiveFlowDirection.RightToLeft);
		tail.TranslationX = mirrored ? -inset : inset;
		tail.TranslationY = layout.Y + Y;
		tail.WidthRequest = Width;
		tail.HeightRequest = Height;
	}

#if IOS || MACCATALYST
	// The input layout forces the native field right-to-left, but an IBAN and its tail always start on the left.
	private void AlignLeft() {
		if (Handler?.PlatformView is UIKit.UITextField field) {
			field.SemanticContentAttribute = UIKit.UISemanticContentAttribute.ForceLeftToRight;
			field.TextAlignment = UIKit.UITextAlignment.Left;
		}
	}
#endif
}