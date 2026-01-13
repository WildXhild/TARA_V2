using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;

namespace Tara.App.Controls
{
    public partial class HighlightedTextBlock : UserControl
    {
        public static readonly DependencyProperty TextProperty = DependencyProperty.Register(nameof(Text), typeof(string), typeof(HighlightedTextBlock), new PropertyMetadata(string.Empty, OnTextChanged));
        public static readonly DependencyProperty HighlightProperty = DependencyProperty.Register(nameof(Highlight), typeof(string), typeof(HighlightedTextBlock), new PropertyMetadata(string.Empty, OnTextChanged));

        public string Text
        {
            get => (string)GetValue(TextProperty);
            set => SetValue(TextProperty, value);
        }

        public string Highlight
        {
            get => (string)GetValue(HighlightProperty);
            set => SetValue(HighlightProperty, value);
        }

        public HighlightedTextBlock()
        {
            InitializeComponent();
        }

        private static void OnTextChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is HighlightedTextBlock ht) ht.UpdateInlines();
        }

        private void UpdateInlines()
        {
            PART_Text.Inlines.Clear();
            var text = Text ?? string.Empty;
            var highlight = Highlight ?? string.Empty;
            if (string.IsNullOrEmpty(highlight))
            {
                PART_Text.Inlines.Add(new Run(text));
                return;
            }

            var idx = text.IndexOf(highlight, StringComparison.OrdinalIgnoreCase);
            if (idx < 0)
            {
                PART_Text.Inlines.Add(new Run(text));
                return;
            }

            if (idx > 0) PART_Text.Inlines.Add(new Run(text.Substring(0, idx)));
            var match = new Run(text.Substring(idx, highlight.Length)) { FontWeight = FontWeights.SemiBold };
            PART_Text.Inlines.Add(match);
            if (idx + highlight.Length < text.Length) PART_Text.Inlines.Add(new Run(text.Substring(idx + highlight.Length)));
        }
    }
}
