import { DOCUMENT } from '@angular/common';
import { HttpInterceptorFn } from '@angular/common/http';
import { inject, Injectable, signal } from '@angular/core';
import { RouterStateSnapshot, TitleStrategy } from '@angular/router';
import { english } from './english';

@Injectable({ providedIn: 'root' })
export class LanguageService {
  private readonly document = inject(DOCUMENT);
  readonly language = signal<'ar' | 'en'>('ar');
  private pageTitle = '';

  constructor() {
    try {
      if (localStorage.getItem('wasalha.language') === 'en') this.language.set('en');
    } catch { /* Storage may be disabled in private browsing. */ }
    this.apply();
  }

  toggle() {
    this.language.update(value => value === 'ar' ? 'en' : 'ar');
    this.apply();
    try { localStorage.setItem('wasalha.language', this.language()); } catch {}
  }

  text(value: string) {
    return this.language() === 'en' ? english.get(value) ?? value : value;
  }

  setPageTitle(value: string) {
    this.pageTitle = value;
    this.apply();
  }

  private apply() {
    const lang = this.language();
    this.document.documentElement.lang = lang;
    this.document.documentElement.dir = lang === 'ar' ? 'rtl' : 'ltr';
    const brand = lang === 'ar' ? 'وصلها' : 'Wasalha';
    this.document.title = this.pageTitle ? `${this.text(this.pageTitle)} | ${brand}` : brand;
  }
}

@Injectable({ providedIn: 'root' })
export class LocalizedTitleStrategy extends TitleStrategy {
  private readonly lang = inject(LanguageService);

  override updateTitle(state: RouterStateSnapshot): void {
    const raw = this.buildTitle(state) ?? '';
    this.lang.setPageTitle(raw.replace(/\s*\|\s*وصلها\s*$/, ''));
  }
}

export const languageInterceptor: HttpInterceptorFn = (request, next) => {
  const language = inject(LanguageService).language();
  return next(request.url.startsWith('/api/') ? request.clone({
    setHeaders: { 'Accept-Language': language === 'ar' ? 'ar-EG' : 'en-US' }
  }) : request);
};
