using System;
using UnityEngine.UIElements;

namespace SpellSimulator.UI
{
    /// <summary>
    /// Libro abierto de dos paginas para las hojas del menu principal (Multijugador, Ajustes, Controles y ayuda, Creditos), con el
    /// mismo lenguaje del grimorio: tapa de cuero (book-cover), cinta, paginas de pergamino con la sombra del lomo (page, page-shade)
    /// y, abajo, una franja de cuero con «Volver». Multijugador y Creditos estan en MainMenu.uxml con estas mismas clases; Ajustes y
    /// Controles se arman aca por codigo. Estilos: MainMenu.uss (seccion «libro»).
    /// </summary>
    public partial class MainMenu
    {
        /// <summary>
        /// Panel a pantalla completa (mm-credits, se oculta con mm-credits--hidden) con fondo oscuro que cierra al tocarlo y el libro.
        /// Devuelve las dos paginas y la franja de abajo, donde va «Volver».
        /// </summary>
        private VisualElement MakeBook(string name, string extraClass, Action close,
            out VisualElement left, out VisualElement right, out VisualElement footer)
        {
            var panel = new VisualElement { name = name };
            panel.AddToClassList("mm-credits");
            panel.AddToClassList("mm-credits--hidden");
            var backdrop = new VisualElement();
            backdrop.AddToClassList("mm-credits-backdrop");
            backdrop.RegisterCallback<ClickEvent>(_ => close());
            panel.Add(backdrop);

            var book = new VisualElement();
            book.AddToClassList("mm-book");
            if (extraClass != null) book.AddToClassList(extraClass);
            var cover = new VisualElement { pickingMode = PickingMode.Ignore };
            cover.AddToClassList("book-cover");
            book.Add(cover);

            var pages = new VisualElement();
            pages.AddToClassList("book-pages");
            pages.AddToClassList("mm-book-pages");
            left = MakePage(true);
            right = MakePage(false);
            pages.Add(left.parent);
            pages.Add(right.parent);
            book.Add(pages);

            var ribbon = new VisualElement { pickingMode = PickingMode.Ignore };
            ribbon.AddToClassList("mm-book-ribbon");
            book.Add(ribbon);

            footer = new VisualElement();
            footer.AddToClassList("mm-book-footer");
            book.Add(footer);
            panel.Add(book);

            var help = new VisualElement { pickingMode = PickingMode.Ignore };
            help.AddToClassList("mm-credits-help");
            var key = new Label("Esc");
            key.AddToClassList("keycap");
            key.AddToClassList("keycap--dark");
            var text = new Label("volver");
            text.AddToClassList("reader-help-text");
            help.Add(key);
            help.Add(text);
            panel.Add(help);

            menu.Add(panel);
            return panel;
        }

        /// <summary>Una pagina (page + sombra del lomo) y, adentro, la caja donde va el contenido (la que se devuelve).</summary>
        private static VisualElement MakePage(bool isLeft)
        {
            var page = new VisualElement();
            page.AddToClassList("page");
            page.AddToClassList("mm-page");
            page.AddToClassList(isLeft ? "mm-page--left" : "mm-page--right");
            var shade = new VisualElement { pickingMode = PickingMode.Ignore };
            shade.AddToClassList("page-shade");
            shade.AddToClassList(isLeft ? "page-shade--left" : "page-shade--right");
            page.Add(shade);
            var content = new VisualElement();
            content.AddToClassList("mm-page-content");
            page.Add(content);
            return content;
        }

        /// <summary>Encabezado de pagina: rotulo chico en mayuscula, titulo en Lora y la linea dorada.</summary>
        private static void PageHead(VisualElement page, string kicker, string title)
        {
            var head = new VisualElement();
            head.AddToClassList("mm-page-head");
            if (!string.IsNullOrEmpty(kicker))
            {
                var k = new Label(kicker.ToUpperInvariant());
                k.AddToClassList("mm-page-kicker");
                head.Add(k);
            }
            var t = new Label(title);
            t.AddToClassList("mm-page-title");
            head.Add(t);
            var rule = new VisualElement { pickingMode = PickingMode.Ignore };
            rule.AddToClassList("mm-page-rule");
            head.Add(rule);
            page.Add(head);
        }
    }
}
