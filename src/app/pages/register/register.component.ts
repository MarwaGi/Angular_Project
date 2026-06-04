import { Component } from '@angular/core';
import { FormBuilder, FormGroup, Validators, AbstractControl, ValidationErrors } from '@angular/forms';
import { Router } from '@angular/router';
import { AuthService } from '../../services/auth.service';

// Validateur personnalisé pour vérifier que les mots de passe correspondent
function passwordMatchValidator(group: AbstractControl): ValidationErrors | null {
  const password = group.get('password')?.value;
  const confirmPassword = group.get('confirmPassword')?.value;
  if (password && confirmPassword && password !== confirmPassword) {
    group.get('confirmPassword')?.setErrors({ passwordMismatch: true });
    return { passwordMismatch: true };
  }
  // Effacer l'erreur si les mots de passe correspondent
  if (group.get('confirmPassword')?.hasError('passwordMismatch')) {
    group.get('confirmPassword')?.setErrors(null);
  }
  return null;
}

@Component({
  selector: 'app-register',
  standalone: false,
  templateUrl: './register.component.html',
  styleUrls: ['./register.component.css']
})
export class RegisterComponent {
  registerForm: FormGroup;
  isLoading = false;
  errorMessage = '';
  successMessage = '';

  constructor(private fb: FormBuilder, private authService: AuthService, private router: Router) {
    this.registerForm = this.fb.group({
      fullName: ['', [Validators.required, Validators.minLength(3)]],
      email: ['', [Validators.required, Validators.email]],
      password: ['', [Validators.required, Validators.minLength(6)]],
      confirmPassword: ['', [Validators.required]],
      phone: ['', [Validators.required, Validators.pattern(/^[0-9]{8,15}$/)]]
    }, { validators: passwordMatchValidator });
  }

  onSubmit() {
    if (this.registerForm.invalid) {
      this.registerForm.markAllAsTouched();
      return;
    }
    this.isLoading = true;
    this.errorMessage = '';
    this.successMessage = '';

    const formValue = this.registerForm.value;
    this.authService.register({
      fullName: formValue.fullName,
      email: formValue.email,
      password: formValue.password,
      confirmPassword: formValue.confirmPassword,
      phoneNumber: formValue.phone,
    }).subscribe({
      next: () => {
        this.isLoading = false;
        this.successMessage = 'Compte créé avec succès. Vous pouvez vous connecter.';
        this.registerForm.reset();
        // Rediriger vers la page de connexion après 1.5s
        setTimeout(() => this.router.navigate(['/login']), 1500);
      },
      error: error => {
        this.isLoading = false;
        // Extraire un message lisible depuis la réponse d'erreur
        if (typeof error?.error === 'string') {
          this.errorMessage = error.error;
        } else if (error?.error?.errors) {
          // Erreur de validation .NET (objet avec clés/messages)
          const messages = Object.values(error.error.errors).flat() as string[];
          this.errorMessage = messages.join(' ');
        } else if (error?.error?.title) {
          this.errorMessage = error.error.title;
        } else {
          this.errorMessage = 'Impossible de créer le compte';
        }
      }
    });
  }

  getError(field: string): string {
    const control = this.registerForm.get(field);
    if (control?.hasError('required')) return 'Ce champ est obligatoire';
    if (control?.hasError('email')) return 'Email invalide';
    if (control?.hasError('minlength')) return `Minimum ${control.errors?.['minlength'].requiredLength} caractères`;
    if (control?.hasError('pattern')) return 'Numéro de téléphone invalide';
    if (control?.hasError('passwordMismatch')) return 'Les mots de passe ne correspondent pas';
    return '';
  }
}
