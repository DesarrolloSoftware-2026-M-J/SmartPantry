import { Component, OnInit, inject, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { FormBuilder, FormControl, ReactiveFormsModule } from '@angular/forms';
import { LocalizationPipe } from '@abp/ng.core';
import { ToasterService } from '@abp/ng.theme.shared';
import { finalize } from 'rxjs';
import { UserPreferenceDto, UserPreferenceService } from '../proxy/user-preferences';
import { ALLERGEN_OPTIONS, MAX_ITEM_LENGTH, MAX_ITEMS_PER_LIST } from './preferences.constants';
import { INGREDIENT_SUGGESTIONS } from './ingredient-dictionary';

@Component({
  selector: 'app-preferences',
  standalone: true,
  imports: [LocalizationPipe, ReactiveFormsModule],
  templateUrl: './preferences.component.html',
})
export class PreferencesComponent implements OnInit {
  private readonly preferenceService = inject(UserPreferenceService);
  private readonly toaster = inject(ToasterService);
  private readonly fb = inject(FormBuilder);

  readonly allergenOptions = ALLERGEN_OPTIONS;
  readonly maxItemLength = MAX_ITEM_LENGTH;
  readonly ingredientSuggestions = INGREDIENT_SUGGESTIONS;

  loading = signal(true);
  error = signal(false);
  saving = signal(false);
  ingredientsFull = signal(false);

  form = this.fb.group({
    showAlerts: this.fb.nonNullable.control<boolean>(true),
    allergens: this.fb.nonNullable.control<string[]>([]),
    ingredients: this.fb.nonNullable.control<string[]>([]),
  });

  // Campo auxiliar para escribir un ingrediente; no forma parte de lo que se guarda.
  newIngredient = new FormControl<string>('', { nonNullable: true });

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.error.set(false);
    this.preferenceService
      .get({ skipHandleError: true })
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: preferences => this.applyPreferences(preferences),
        error: () => this.error.set(true),
      });
  }

  isAllergenSelected(value: string): boolean {
    return this.form.controls.allergens.value.includes(value);
  }

  toggleAllergen(value: string, checked: boolean): void {
    const current = this.form.controls.allergens.value.filter(v => v !== value);
    this.form.controls.allergens.setValue(checked ? [...current, value] : current);
  }

  addIngredient(): void {
    const text = this.newIngredient.value.trim().toLowerCase();
    if (!text) {
      return;
    }

    const current = this.form.controls.ingredients.value;
    if (current.includes(text)) {
      this.newIngredient.reset();
      return;
    }
    if (current.length >= MAX_ITEMS_PER_LIST) {
      this.ingredientsFull.set(true);
      return;
    }

    this.form.controls.ingredients.setValue([...current, text]);
    this.newIngredient.reset();
    this.ingredientsFull.set(false);
  }

  removeIngredient(value: string): void {
    this.form.controls.ingredients.setValue(
      this.form.controls.ingredients.value.filter(v => v !== value),
    );
    this.ingredientsFull.set(false);
  }

  save(): void {
    if (this.saving()) {
      return;
    }

    const value = this.form.getRawValue();
    this.saving.set(true);
    this.preferenceService
      .update(
        {
          allergens: value.allergens,
          ingredients: value.ingredients,
          showAlerts: value.showAlerts,
        },
        { skipHandleError: true },
      )
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe({
        next: saved => {
          this.applyPreferences(saved);
          this.toaster.success('::Preferences:Saved');
        },
        error: err => this.onSaveError(err),
      });
  }

  private applyPreferences(preferences: UserPreferenceDto): void {
    this.form.reset({
      showAlerts: preferences.showAlerts ?? true,
      allergens: preferences.allergens ?? [],
      ingredients: preferences.ingredients ?? [],
    });
  }

  private onSaveError(err: HttpErrorResponse): void {
    if (err?.status === 400) {
      const message = err.error?.error?.message;
      if (message) {
        this.toaster.error(message);
        return;
      }
    }
    this.toaster.error('::Preferences:SaveError');
  }
}
