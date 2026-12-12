import { DOCUMENT, effect, inject, Injectable, signal } from '@angular/core';
import { Meta, Title } from '@angular/platform-browser';
import { ActivatedRouteSnapshot, RouterStateSnapshot, TitleStrategy } from '@angular/router';
import { TranslateService } from '@ngx-translate/core';
import { isLanguage, LanguageCode, LANGUAGES, LanguageService } from '../i18n/language.service';

const SITE_NAME = 'ÂmeSensible';
const DEFAULT_DESCRIPTION = 'seo.home';

interface Page {
  path: string;
  /** Language asked by the address (`?lang=`): each language has its own address for the search engines. */
  language: LanguageCode | null;
  titleKey?: string;
  descriptionKey: string;
}

/**
 * Title, description and addresses of the current page, for the browser tab and the search engines.
 * The routes give translation keys: `title`, and `data.description` for the public pages.
 */
@Injectable({ providedIn: 'root' })
export class SeoService extends TitleStrategy {
  private readonly title = inject(Title);
  private readonly meta = inject(Meta);
  private readonly document = inject(DOCUMENT);
  private readonly translate = inject(TranslateService);
  private readonly language = inject(LanguageService);

  private readonly page = signal<Page | null>(null);
  private readonly content = signal<{ title: string; description: string } | null>(null);
  private readonly missing = signal(false);

  constructor() {
    super();
    effect(() => this.render());
  }

  override updateTitle(snapshot: RouterStateSnapshot): void {
    const path = snapshot.url.split(/[?#]/)[0];
    if (path !== this.page()?.path) {
      this.content.set(null);
      this.missing.set(false);
    }
    let route: ActivatedRouteSnapshot = snapshot.root;
    while (route.firstChild) {
      route = route.firstChild;
    }
    const language = snapshot.root.queryParamMap.get('lang');
    this.page.set({
      path,
      language: isLanguage(language) ? language : null,
      titleKey: this.buildTitle(snapshot),
      descriptionKey: route.data['description'] ?? DEFAULT_DESCRIPTION,
    });
  }

  /** For a page about one thing: replaces the texts of the route until the next page. */
  describe(content: { title: string; description: string }): void {
    this.content.set(content);
  }

  /** The server always answers 200: tells the search engines that the content does not exist. */
  setMissing(missing: boolean): void {
    this.missing.set(missing);
  }

  private render(): void {
    const page = this.page();
    const content = this.content();
    this.language.current(); // the texts change with the language
    if (!page) {
      return;
    }
    const title = content?.title ?? (page.titleKey && this.translate.instant(page.titleKey));
    this.title.setTitle(title ? `${title} – ${SITE_NAME}` : SITE_NAME);
    this.meta.updateTag({
      name: 'description',
      content: content?.description ?? this.translate.instant(page.descriptionKey),
    });
    if (this.missing()) {
      this.meta.updateTag({ name: 'robots', content: 'noindex' });
    } else {
      this.meta.removeTag('name="robots"');
    }

    const url = (language: LanguageCode | null) =>
      this.document.location.origin + page.path + (language ? `?lang=${language}` : '');
    this.setLink('canonical', url(page.language));
    this.setLink('alternate', url(null), 'x-default');
    for (const { code } of LANGUAGES) {
      this.setLink('alternate', url(code), code);
    }
  }

  private setLink(rel: string, href: string, hreflang?: string): void {
    const selector = `link[rel="${rel}"]` + (hreflang ? `[hreflang="${hreflang}"]` : '');
    let link = this.document.head.querySelector<HTMLLinkElement>(selector);
    if (!link) {
      link = this.document.createElement('link');
      link.rel = rel;
      if (hreflang) {
        link.hreflang = hreflang;
      }
      this.document.head.append(link);
    }
    link.href = href;
  }
}
