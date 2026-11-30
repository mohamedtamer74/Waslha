import { ApplicationConfig, provideZoneChangeDetection } from '@angular/core';
import { provideRouter, TitleStrategy } from '@angular/router';
import { languageInterceptor, LocalizedTitleStrategy } from './language.service';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import { provideHotToastConfig } from '@ngxpert/hot-toast';
import { routes } from './app.routes';

export const appConfig: ApplicationConfig = {
  providers: [
    provideZoneChangeDetection({ eventCoalescing: true }),
    provideRouter(routes),
    provideHttpClient(withInterceptors([languageInterceptor])),
    { provide: TitleStrategy, useClass: LocalizedTitleStrategy },
    provideHotToastConfig({ position: 'bottom-left', duration: 3200, dismissible: true, visibleToasts: 4 })
  ]
};

