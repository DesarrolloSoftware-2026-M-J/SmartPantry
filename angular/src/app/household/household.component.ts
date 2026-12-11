import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { FormBuilder, FormControl, ReactiveFormsModule } from '@angular/forms';
import { LocalizationPipe } from '@abp/ng.core';
import { Confirmation, ConfirmationService, ToasterService } from '@abp/ng.theme.shared';
import { finalize } from 'rxjs';
import { HouseholdMemberDto, HouseholdMemberService } from '../proxy/household-members';
import {
  ALLERGEN_OPTIONS,
  MAX_ITEM_LENGTH,
  MAX_ITEMS_PER_LIST,
} from '../preferences/preferences.constants';
import { INGREDIENT_SUGGESTIONS } from '../preferences/ingredient-dictionary';
import { MAX_MEMBERS, MAX_NAME_LENGTH } from './household.constants';

@Component({
  selector: 'app-household',
  standalone: true,
  imports: [LocalizationPipe, ReactiveFormsModule],
  templateUrl: './household.component.html',
})
export class HouseholdComponent implements OnInit {
  private readonly memberService = inject(HouseholdMemberService);
  private readonly toaster = inject(ToasterService);
  private readonly confirmation = inject(ConfirmationService);
  private readonly fb = inject(FormBuilder);

  readonly allergenOptions = ALLERGEN_OPTIONS;
  readonly ingredientSuggestions = INGREDIENT_SUGGESTIONS;
  readonly maxItemLength = MAX_ITEM_LENGTH;
  readonly maxMembers = MAX_MEMBERS;
  readonly maxNameLength = MAX_NAME_LENGTH;

  members = signal<HouseholdMemberDto[]>([]);
  loading = signal(true);
  error = signal(false);
  saving = signal(false);
  formOpen = signal(false);
  editingId = signal<string | null>(null);
  nameError = signal(false);
  ingredientsFull = signal(false);

  canAdd = computed(() => this.members().length < MAX_MEMBERS);
  // Parámetros del texto "{0} de {1} integrantes" (el pipe solo acepta texto).
  countParams = computed(() => [String(this.members().length), String(MAX_MEMBERS)]);

  form = this.fb.group({
    name: this.fb.nonNullable.control<string>(''),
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
    this.memberService
      .getList({ skipHandleError: true })
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: result => this.members.set(this.sorted(result.items ?? [])),
        error: () => this.error.set(true),
      });
  }

  allergenLabelKey(tag: string): string | undefined {
    return ALLERGEN_OPTIONS.find(option => option.value === tag)?.labelKey;
  }

  startCreate(): void {
    this.resetForm({ name: '', allergens: [], ingredients: [] });
    this.editingId.set(null);
    this.formOpen.set(true);
  }

  startEdit(member: HouseholdMemberDto): void {
    this.resetForm({
      name: member.name ?? '',
      allergens: member.allergens ?? [],
      ingredients: member.ingredients ?? [],
    });
    this.editingId.set(member.id ?? null);
    this.formOpen.set(true);
  }

  cancel(): void {
    this.closeForm();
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
    const name = value.name.trim();
    if (!name) {
      this.nameError.set(true);
      return;
    }
    this.nameError.set(false);

    const body = { name, allergens: value.allergens, ingredients: value.ingredients };
    const id = this.editingId();
    const request$ = id
      ? this.memberService.update(id, body, { skipHandleError: true })
      : this.memberService.create(body, { skipHandleError: true });

    this.saving.set(true);
    request$.pipe(finalize(() => this.saving.set(false))).subscribe({
      next: saved => {
        this.members.update(list =>
          this.sorted(id ? list.map(m => (m.id === saved.id ? saved : m)) : [...list, saved]),
        );
        this.closeForm();
        this.toaster.success('::Household:Saved');
      },
      error: err => this.onSaveError(err),
    });
  }

  remove(member: HouseholdMemberDto): void {
    this.confirmation
      .warn('::Household:DeleteConfirm', '::Household:DeleteTitle', {
        messageLocalizationParams: [member.name ?? ''],
      })
      .subscribe(status => {
        if (status === Confirmation.Status.confirm) {
          this.delete(member);
        }
      });
  }

  private delete(member: HouseholdMemberDto): void {
    if (!member.id) {
      return;
    }

    this.memberService.delete(member.id, { skipHandleError: true }).subscribe({
      next: () => {
        this.members.update(list => list.filter(m => m.id !== member.id));
        if (this.editingId() === member.id) {
          this.closeForm();
        }
        this.toaster.success('::Household:Deleted');
      },
      error: err => {
        if (err?.status === 404) {
          this.toaster.warn('::Household:NotFound');
          this.load();
          return;
        }
        this.toaster.error('::Household:DeleteError');
      },
    });
  }

  private onSaveError(err: HttpErrorResponse): void {
    if (err?.status === 404) {
      this.toaster.warn('::Household:NotFound');
      this.closeForm();
      this.load();
      return;
    }
    if (err?.status === 400) {
      const message = err.error?.error?.message;
      if (message) {
        this.toaster.error(message);
        return;
      }
    }
    this.toaster.error('::Household:SaveError');
  }

  private closeForm(): void {
    this.formOpen.set(false);
    this.editingId.set(null);
    this.nameError.set(false);
    this.ingredientsFull.set(false);
    this.newIngredient.reset();
  }

  private resetForm(value: { name: string; allergens: string[]; ingredients: string[] }): void {
    this.form.reset(value);
    this.newIngredient.reset();
    this.nameError.set(false);
    this.ingredientsFull.set(false);
  }

  private sorted(list: HouseholdMemberDto[]): HouseholdMemberDto[] {
    return [...list].sort((a, b) =>
      (a.name ?? '').localeCompare(b.name ?? '', undefined, { sensitivity: 'base' }),
    );
  }
}
