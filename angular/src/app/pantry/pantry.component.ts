import { Component, OnInit, computed, inject, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { LocalizationPipe, ListService, PagedResultDto } from '@abp/ng.core';
import { Confirmation, ConfirmationService, ToasterService } from '@abp/ng.theme.shared';
import { PantryItemDto, PantryItemService, PantryItemStatus } from '../proxy/pantry-items';
import { catchError, finalize, of } from 'rxjs';
import { PreferenceAlertComponent } from '../preference-alert/preference-alert.component';

@Component({
  selector: 'app-pantry',
  standalone: true,
  imports: [LocalizationPipe, DatePipe, ReactiveFormsModule, PreferenceAlertComponent],
  providers: [ListService],
  templateUrl: './pantry.component.html',
  styleUrl: './pantry.component.scss',
})
export class PantryComponent implements OnInit {
  readonly list = inject(ListService);
  private readonly pantryItemService = inject(PantryItemService);
  private readonly confirmation = inject(ConfirmationService);
  private readonly toaster = inject(ToasterService);
  private readonly fb = inject(FormBuilder);

  readonly Status = PantryItemStatus;

  items = signal<PantryItemDto[]>([]);
  totalCount = signal(0);
  loading = signal(true);
  error = signal(false);

  editing = signal<PantryItemDto | null>(null);
  saving = signal(false);

  readonly maxNoteLength = 500;
  noteEditing = signal<PantryItemDto | null>(null);
  savingNote = signal(false);
  noteControl = this.fb.control<string>('', [Validators.maxLength(this.maxNoteLength)]);

  consumeEditing = signal<PantryItemDto | null>(null);
  savingConsume = signal(false);
  consumeControl = this.fb.control<number | null>(null);

  form = this.fb.group({
    quantity: this.fb.control<number | null>(null, [Validators.min(0.001)]),
    unit: this.fb.control<string>('', [Validators.maxLength(32)]),
    expirationDate: this.fb.control<string | null>(null),
  });

  totalPages = computed(() =>
    Math.max(1, Math.ceil(this.totalCount() / this.list.maxResultCount)),
  );

  ngOnInit(): void {
    this.list
      .hookToQuery(query => {
        this.loading.set(true);
        this.error.set(false);
        return this.pantryItemService.getList(query, { skipHandleError: true }).pipe(
          catchError(() => {
            this.error.set(true);
            return of({ items: [], totalCount: 0 } as PagedResultDto<PantryItemDto>);
          }),
          finalize(() => this.loading.set(false)),
        );
      })
      .subscribe(result => {
        this.items.set(result.items ?? []);
        this.totalCount.set(result.totalCount ?? 0);
      });
  }

  retry(): void {
    this.list.get();
  }

  isIncomplete(item: PantryItemDto): boolean {
    return item.quantity == null || !item.expirationDate;
  }

  expirationBadge(
    item: PantryItemDto,
  ): { key: string; css: string; days: number } | null {
    const days = item.daysUntilExpiration;
    if (!item.isExpiringSoon || days == null) {
      return null;
    }
    if (days < 0) {
      return { key: '::Pantry:Expired', css: 'bg-danger', days };
    }
    if (days === 0) {
      return { key: '::Pantry:ExpiresToday', css: 'bg-warning text-dark', days };
    }
    if (days === 1) {
      return { key: '::Pantry:ExpiresTomorrow', css: 'bg-warning text-dark', days };
    }
    return { key: '::Pantry:ExpiresInDays', css: 'bg-warning text-dark', days };
  }

  /** Cantidad con su unidad, por ejemplo "300 g". Sin unidad, solo el número. */
  formatAmount(value: number | null | undefined, unit: string | null | undefined): string {
    return unit ? `${value} ${unit}` : `${value}`;
  }

  startEdit(item: PantryItemDto): void {
    this.editing.set(item);
    this.form.reset({
      quantity: item.quantity ?? null,
      unit: item.unit ?? '',
      expirationDate: item.expirationDate ?? null,
    });
  }

  cancelEdit(): void {
    this.editing.set(null);
  }

  startNote(item: PantryItemDto): void {
    this.noteEditing.set(item);
    this.noteControl.reset(item.note ?? '');
  }

  cancelNote(): void {
    this.noteEditing.set(null);
  }

  saveNote(): void {
    const item = this.noteEditing();
    if (!item) {
      return;
    }
    if (this.noteControl.invalid) {
      this.noteControl.markAsTouched();
      return;
    }

    const note = (this.noteControl.value ?? '').trim() || null;
    this.savingNote.set(true);
    this.pantryItemService
      .updateNote(item.id!, { note }, { skipHandleError: true })
      .pipe(finalize(() => this.savingNote.set(false)))
      .subscribe({
        next: () => {
          this.toaster.success(note ? '::Pantry:NoteSaved' : '::Pantry:NoteDeleted');
          this.noteEditing.set(null);
          this.list.get();
        },
        error: err => this.onActionError(err),
      });
  }

  save(): void {
    const item = this.editing();
    if (!item) {
      return;
    }
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    this.saving.set(true);
    this.pantryItemService
      .update(
        item.id!,
        {
          quantity: value.quantity ?? undefined,
          unit: value.unit?.trim() || undefined,
          expirationDate: value.expirationDate || undefined,
        },
        { skipHandleError: true },
      )
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe({
        next: () => {
          this.toaster.success('::Pantry:Saved');
          this.editing.set(null);
          this.list.get();
        },
        error: err => this.onActionError(err),
      });
  }

  startConsume(item: PantryItemDto): void {
    this.consumeEditing.set(item);
    if (item.quantity != null) {
      // Con cantidad: viene precargada con todo lo que queda; se puede bajar.
      this.consumeControl.setValidators([
        Validators.required,
        Validators.min(0.001),
        Validators.max(item.quantity),
      ]);
      this.consumeControl.reset(item.quantity);
    } else {
      // Sin cantidad: el backend solo permite consumir completo.
      this.consumeControl.clearValidators();
      this.consumeControl.reset(null);
    }
    this.consumeControl.updateValueAndValidity();
  }

  cancelConsume(): void {
    this.consumeEditing.set(null);
  }

  saveConsume(): void {
    const item = this.consumeEditing();
    if (!item) {
      return;
    }
    if (this.consumeControl.invalid) {
      this.consumeControl.markAsTouched();
      return;
    }

    // Amount nulo = consumo total. Si pide todo lo que queda, también va nulo.
    const typed = item.quantity != null ? this.consumeControl.value : null;
    const consumesAll = typed == null || typed >= (item.quantity ?? 0);
    const amount = consumesAll ? null : typed;

    this.savingConsume.set(true);
    this.pantryItemService
      .consume(item.id!, { amount }, { skipHandleError: true })
      .pipe(finalize(() => this.savingConsume.set(false)))
      .subscribe({
        next: result => {
          if (amount == null) {
            this.toaster.success('::Pantry:ConsumedAll');
          } else {
            this.toaster.success('::Pantry:ConsumedPartial', undefined, {
              messageLocalizationParams: [
                this.formatAmount(amount, item.unit),
                this.formatAmount(result.quantity, item.unit),
              ],
            });
          }
          this.consumeEditing.set(null);
          this.list.get();
        },
        error: err => this.onActionError(err),
      });
  }

  delete(item: PantryItemDto): void {
    this.confirmation
      .warn('::Pantry:ConfirmDeleteMessage', '::Pantry:ConfirmDeleteTitle')
      .subscribe(status => {
        if (status !== Confirmation.Status.confirm) {
          return;
        }
        this.pantryItemService.delete(item.id!, { skipHandleError: true }).subscribe({
          next: () => {
            this.toaster.success('::Pantry:Deleted');
            this.list.get();
          },
          error: err => this.onActionError(err),
        });
      });
  }

  private onActionError(err: HttpErrorResponse): void {
    if (err?.status === 404) {
      this.toaster.warn('::Pantry:ItemNotFound');
      this.editing.set(null);
      this.noteEditing.set(null);
      this.consumeEditing.set(null);
      this.list.get();
      return;
    }

    if (err?.status === 400) {
      const apiError = err.error?.error;
      const details = (apiError?.validationErrors ?? [])
        .map((e: { message: string }) => e.message)
        .join(' ');
      const message = details || apiError?.message;
      if (message) {
        this.toaster.error(message);
        return;
      }
    }

    this.toaster.error('::Pantry:ActionError');
  }
}
