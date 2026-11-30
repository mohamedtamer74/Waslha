import { Injectable, inject, signal } from '@angular/core';
import { driver, type DriveStep } from 'driver.js';
import { LanguageService } from './language.service';

const SEEN_KEY = 'wasalha.tour.seen';

/**
 * First-run guided tour built on driver.js. A shell calls {@link autoStart} once
 * it is mounted; the topbar button can replay the tour at any time.
 */
@Injectable({ providedIn: 'root' })
export class ProductTourService {
  private readonly lang = inject(LanguageService);
  private readonly running = signal(false);

  readonly active = this.running.asReadonly();

  start() {
    if (this.running()) return;
    const instance = driver({
      showProgress: true,
      animate: true,
      smoothScroll: true,
      allowClose: true,
      overlayColor: 'rgba(0, 0, 0, .62)',
      popoverClass: 'wasalha-tour',
      progressText: '{{current}} / {{total}}',
      nextBtnText: this.lang.text('التالي'),
      prevBtnText: this.lang.text('السابق'),
      doneBtnText: this.lang.text('تمام'),
      steps: this.buildSteps(),
      onDestroyed: () => {
        this.running.set(false);
        this.markSeen();
      }
    });
    this.running.set(true);
    instance.drive();
  }

  autoStart() {
    if (this.running() || this.seen()) return;
    // Give the shell a frame to render the highlighted elements.
    setTimeout(() => this.start());
  }

  private buildSteps(): DriveStep[] {
    const t = (value: string) => this.lang.text(value);
    return [
      {
        popover: {
          title: t('أهلاً بيك في وصلها'),
          description: t('جولة سريعة على أهم عناصر اللوحة.')
        }
      },
      {
        element: '.admin-navigation-panel',
        skipMissingElement: true,
        popover: {
          title: t('التنقل بين الأقسام'),
          description: t('من هنا تتنقل بين أقسام اللوحة، والقسم الحالي بيتفتح تلقائيًا.')
        }
      },
      {
        element: '.cmd-trigger',
        skipMissingElement: true,
        popover: {
          title: t('بحث سريع'),
          description: t('اضغط على البحث أو استخدم اختصار لوحة المفاتيح للوصول لأي صفحة بسرعة.')
        }
      },
      {
        element: '#main',
        skipMissingElement: true,
        popover: {
          title: t('محتوى الصفحة'),
          description: t('هنا بتظهر تفاصيل الصفحة اللي بتشتغل عليها.')
        }
      },
      {
        element: '.admin-desktop-logout',
        skipMissingElement: true,
        popover: {
          title: t('تسجيل الخروج'),
          description: t('لما تخلص شغل، سجّل خروجك من هنا.')
        }
      }
    ];
  }

  private seen(): boolean {
    try {
      return localStorage.getItem(SEEN_KEY) === '1';
    } catch {
      return true;
    }
  }

  private markSeen() {
    try {
      localStorage.setItem(SEEN_KEY, '1');
    } catch {
      /* storage unavailable */
    }
  }
}
