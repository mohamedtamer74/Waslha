import { LanguageSwitchComponent } from './language-switch.component';
import { ThemeSwitchComponent } from './theme-switch.component';
import { LanguageService } from "./language.service";
import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { Box, Eye, EyeOff, LockKeyhole, LucideAngularModule, ShieldCheck, UserRound } from 'lucide-angular';
import { errorMessage, WasalhaApi } from './api';

@Component({
  imports: [LanguageSwitchComponent, ThemeSwitchComponent, ReactiveFormsModule, LucideAngularModule],
  templateUrl: './login.component.html'
})
export class LoginComponent {
  readonly lang = inject(LanguageService);
  readonly api = inject(WasalhaApi);
  private readonly router = inject(Router);
  readonly visible = signal(false);
  readonly busy = signal(false);
  readonly error = signal('');
  readonly icons = { Box, UserRound, LockKeyhole, Eye, EyeOff, ShieldCheck };
  readonly form = inject(FormBuilder).nonNullable.group({
    username: ['', Validators.required], password: ['', Validators.required]
  });

  async submit() {
    if (this.busy()) return;
    this.form.markAllAsTouched();
    const { username, password } = this.form.getRawValue();
    if (this.form.invalid || !username.trim()) {
      this.error.set('اكتب اسم المستخدم وكلمة المرور.');
      return;
    }
    this.busy.set(true); this.error.set('');
    try {
      const workspace = await this.api.signIn(username.trim(), password);
      this.form.controls.password.reset();
      await this.router.navigateByUrl(workspace, { replaceUrl: true });
    } catch (error) { this.error.set(errorMessage(error)); }
    finally { this.busy.set(false); }
  }
}
