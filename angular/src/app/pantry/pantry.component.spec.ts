import { HttpErrorResponse } from '@angular/common/http';
import { Pipe, PipeTransform } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { LIST_QUERY_DEBOUNCE_TIME, LocalizationPipe } from '@abp/ng.core';
import { Confirmation, ConfirmationService, ToasterService } from '@abp/ng.theme.shared';
import { Subject, of, throwError } from 'rxjs';
import { vi } from 'vitest';
import { PantryItemDto, PantryItemService, PantryItemStatus } from '../proxy/pantry-items';
import { PantryComponent } from './pantry.component';
import { PreferenceAlertComponent } from '../preference-alert/preference-alert.component';
import { PreferenceAlertStatus } from '../proxy/preference-alerts';

// Reemplaza al pipe de localizacion: devuelve la clave tal cual, asi no depende del backend.
@Pipe({ name: 'abpLocalization', standalone: true })
class FakeLocalizationPipe implements PipeTransform {
  transform(value: unknown): string {
    return String(value);
  }
}

const makeItem = (overrides: Partial<PantryItemDto> = {}): PantryItemDto =>
  ({
    id: 'item-1',
    productName: 'Arroz',
    productBrand: 'Gallo',
    quantity: 2,
    unit: 'kg',
    expirationDate: '2026-12-15',
    status: PantryItemStatus.Active,
    ...overrides,
  }) as PantryItemDto;

describe('PantryComponent', () => {
  let fixture: ComponentFixture<PantryComponent>;
  let component: PantryComponent;

  const service = {
    getList: vi.fn(),
    update: vi.fn(),
    updateNote: vi.fn(),
    consume: vi.fn(),
    markAsConsumed: vi.fn(),
    delete: vi.fn(),
  };
  const confirmation = { info: vi.fn(), warn: vi.fn() };
  const toaster = { success: vi.fn(), warn: vi.fn(), error: vi.fn() };

  beforeEach(() => {
    vi.useFakeTimers();
    vi.resetAllMocks();
    confirmation.info.mockReturnValue(of(Confirmation.Status.confirm));
    confirmation.warn.mockReturnValue(of(Confirmation.Status.confirm));

    TestBed.configureTestingModule({
      imports: [PantryComponent],
      providers: [
        { provide: PantryItemService, useValue: service },
        { provide: ConfirmationService, useValue: confirmation },
        { provide: ToasterService, useValue: toaster },
        { provide: LIST_QUERY_DEBOUNCE_TIME, useValue: 0 },
      ],
    });
    TestBed.overrideComponent(PantryComponent, {
      remove: { imports: [LocalizationPipe] },
      add: { imports: [FakeLocalizationPipe] },
    });
    TestBed.overrideComponent(PreferenceAlertComponent, {
      remove: { imports: [LocalizationPipe] },
      add: { imports: [FakeLocalizationPipe] },
    });
  });

  afterEach(() => {
    vi.useRealTimers();
  });

  async function refresh(): Promise<void> {
    fixture.detectChanges();
    await vi.advanceTimersByTimeAsync(10);
    fixture.detectChanges();
  }

  async function render(): Promise<void> {
    fixture = TestBed.createComponent(PantryComponent);
    component = fixture.componentInstance;
    await refresh();
  }

  const html = () => fixture.nativeElement as HTMLElement;

  const buttonByKey = (key: string): HTMLButtonElement | undefined =>
    Array.from(html().querySelectorAll('button')).find(b => b.textContent?.includes(key));

  it('muestra el estado de carga mientras espera al backend', async () => {
    service.getList.mockReturnValue(new Subject());
    await render();

    expect(html().querySelector('.spinner-border')).not.toBeNull();
  });

  it('muestra el error y permite reintentar', async () => {
    service.getList.mockReturnValue(throwError(() => new HttpErrorResponse({ status: 500 })));
    await render();
    expect(html().querySelector('.alert-danger')).not.toBeNull();

    service.getList.mockReturnValue(of({ items: [makeItem()], totalCount: 1 }));
    buttonByKey('::Pantry:Retry')!.click();
    await refresh();

    expect(html().querySelector('.alert-danger')).toBeNull();
    expect(html().querySelectorAll('tbody tr').length).toBe(1);
  });

  it('muestra el mensaje de despensa vacia', async () => {
    service.getList.mockReturnValue(of({ items: [], totalCount: 0 }));
    await render();

    expect(html().querySelector('.alert-info')).not.toBeNull();
    expect(html().querySelector('table')).toBeNull();
  });

  it('lista los items y marca los de datos incompletos', async () => {
    service.getList.mockReturnValue(
      of({
        items: [makeItem(), makeItem({ id: 'item-2', quantity: undefined })],
        totalCount: 2,
      }),
    );
    await render();

    expect(html().querySelectorAll('tbody tr').length).toBe(2);
    expect(html().querySelectorAll('.badge.bg-warning').length).toBe(1);
  });

  it('no permite editar ni consumir un item consumido, pero si eliminarlo', async () => {
    service.getList.mockReturnValue(
      of({ items: [makeItem({ status: PantryItemStatus.Consumed })], totalCount: 1 }),
    );
    await render();

    expect(buttonByKey('::Pantry:Edit')).toBeUndefined();
    expect(buttonByKey('::Pantry:Consume')).toBeUndefined();
    expect(buttonByKey('::Pantry:Delete')).toBeDefined();
  });

  it('elimina el item tras confirmar', async () => {
    service.getList.mockReturnValue(of({ items: [makeItem()], totalCount: 1 }));
    service.delete.mockReturnValue(of(undefined));
    await render();

    buttonByKey('::Pantry:Delete')!.click();
    await refresh();

    expect(service.delete).toHaveBeenCalledWith('item-1', { skipHandleError: true });
    expect(toaster.success).toHaveBeenCalled();
  });

  it('no elimina si se cancela la confirmacion', async () => {
    confirmation.warn.mockReturnValue(of(Confirmation.Status.reject));
    service.getList.mockReturnValue(of({ items: [makeItem()], totalCount: 1 }));
    await render();

    buttonByKey('::Pantry:Delete')!.click();
    await refresh();

    expect(service.delete).not.toHaveBeenCalled();
  });

  it('avisa y recarga si el item ya no existe (404)', async () => {
    service.getList.mockReturnValue(of({ items: [makeItem()], totalCount: 1 }));
    service.delete.mockReturnValue(throwError(() => new HttpErrorResponse({ status: 404 })));
    await render();

    buttonByKey('::Pantry:Delete')!.click();
    await refresh();

    expect(toaster.warn).toHaveBeenCalledWith('::Pantry:ItemNotFound');
    expect(service.getList.mock.calls.length).toBeGreaterThanOrEqual(2);
  });

  it('valida la cantidad y envia los cambios al guardar', async () => {
    service.getList.mockReturnValue(of({ items: [makeItem()], totalCount: 1 }));
    service.update.mockReturnValue(of(makeItem({ quantity: 5 })));
    await render();

    buttonByKey('::Pantry:Edit')!.click();
    await refresh();
    expect(component.form.value.quantity).toBe(2);

    component.form.controls.quantity.setValue(0);
    component.save();
    expect(service.update).not.toHaveBeenCalled();

    component.form.controls.quantity.setValue(5);
    component.save();
    expect(service.update).toHaveBeenCalledWith(
      'item-1',
      { quantity: 5, unit: 'kg', expirationDate: '2026-12-15' },
      { skipHandleError: true },
    );
  });
  describe('insignia de vencimiento', () => {
    const badges = () => html().querySelectorAll('.expiry-badge');

    it.each([
      [2, true, '::Pantry:ExpiresInDays', 'bg-warning'],
      [1, true, '::Pantry:ExpiresTomorrow', 'bg-warning'],
      [0, true, '::Pantry:ExpiresToday', 'bg-warning'],
      [-2, true, '::Pantry:Expired', 'bg-danger'],
    ])(
      'destaca un item con %i dias restantes',
      async (days, isExpiringSoon, key, cssClass) => {
        service.getList.mockReturnValue(
          of({
            items: [makeItem({ daysUntilExpiration: days, isExpiringSoon })],
            totalCount: 1,
          }),
        );
        await render();

        expect(badges().length).toBe(1);
        expect(badges()[0].classList.contains(cssClass)).toBe(true);
        expect(badges()[0].textContent).toContain(key);
      },
    );

    it('no destaca un item que vence fuera del umbral', async () => {
      service.getList.mockReturnValue(
        of({
          items: [makeItem({ daysUntilExpiration: 10, isExpiringSoon: false })],
          totalCount: 1,
        }),
      );
      await render();

      expect(badges().length).toBe(0);
    });

    it('no destaca un item sin fecha de vencimiento', async () => {
      service.getList.mockReturnValue(
        of({
          items: [
            makeItem({
              expirationDate: undefined,
              daysUntilExpiration: undefined,
              isExpiringSoon: false,
            }),
          ],
          totalCount: 1,
        }),
      );
      await render();

      expect(badges().length).toBe(0);
    });

    it('no destaca un item consumido aunque este vencido', async () => {
      service.getList.mockReturnValue(
        of({
          items: [
            makeItem({
              status: PantryItemStatus.Consumed,
              daysUntilExpiration: -3,
              isExpiringSoon: false,
            }),
          ],
          totalCount: 1,
        }),
      );
      await render();

      expect(badges().length).toBe(0);
    });
  });

  describe('nota privada', () => {
    const noteText = () => html().querySelector('tbody small.text-muted');

    it('muestra la nota del item y no muestra nada si no tiene', async () => {
      service.getList.mockReturnValue(
        of({
          items: [makeItem({ note: 'comprar en el mayorista' }), makeItem({ id: 'item-2' })],
          totalCount: 2,
        }),
      );
      await render();

      const notes = html().querySelectorAll('tbody small.text-muted');
      expect(notes.length).toBe(1);
      expect(notes[0].textContent).toContain('comprar en el mayorista');
    });

    it('permite abrir la nota tambien en un item consumido', async () => {
      service.getList.mockReturnValue(
        of({
          items: [makeItem({ status: PantryItemStatus.Consumed, note: 'historial' })],
          totalCount: 1,
        }),
      );
      await render();

      expect(buttonByKey('::Pantry:Edit')).toBeUndefined();
      buttonByKey('::Pantry:Note')!.click();
      await refresh();

      expect(component.noteEditing()?.id).toBe('item-1');
      expect(component.noteControl.value).toBe('historial');
    });

    it('guarda la nota recortada, avisa y cierra el panel', async () => {
      service.getList.mockReturnValue(of({ items: [makeItem()], totalCount: 1 }));
      service.updateNote.mockReturnValue(of(makeItem({ note: 'comprar' })));
      await render();

      buttonByKey('::Pantry:Note')!.click();
      await refresh();
      component.noteControl.setValue('  comprar  ');
      component.saveNote();

      expect(service.updateNote).toHaveBeenCalledWith(
        'item-1',
        { note: 'comprar' },
        { skipHandleError: true },
      );
      expect(toaster.success).toHaveBeenCalledWith('::Pantry:NoteSaved');
      expect(component.noteEditing()).toBeNull();
      expect(service.getList.mock.calls.length).toBeGreaterThanOrEqual(2);
    });

    it('borra la nota si se guarda vacia o en blanco', async () => {
      service.getList.mockReturnValue(
        of({ items: [makeItem({ note: 'vieja' })], totalCount: 1 }),
      );
      service.updateNote.mockReturnValue(of(makeItem({ note: undefined })));
      await render();

      buttonByKey('::Pantry:Note')!.click();
      await refresh();
      component.noteControl.setValue('   ');
      component.saveNote();

      expect(service.updateNote).toHaveBeenCalledWith(
        'item-1',
        { note: null },
        { skipHandleError: true },
      );
      expect(toaster.success).toHaveBeenCalledWith('::Pantry:NoteDeleted');
    });

    it('no llama al servidor si la nota supera el maximo', async () => {
      service.getList.mockReturnValue(of({ items: [makeItem()], totalCount: 1 }));
      await render();

      buttonByKey('::Pantry:Note')!.click();
      await refresh();
      component.noteControl.setValue('a'.repeat(component.maxNoteLength + 1));
      component.saveNote();
      await refresh();

      expect(service.updateNote).not.toHaveBeenCalled();
      expect(component.noteEditing()).not.toBeNull();
      expect(html().textContent).toContain('::Pantry:NoteTooLong');
    });

    it('permite escribir exactamente el maximo', async () => {
      service.getList.mockReturnValue(of({ items: [makeItem()], totalCount: 1 }));
      service.updateNote.mockReturnValue(of(makeItem()));
      await render();

      buttonByKey('::Pantry:Note')!.click();
      await refresh();
      component.noteControl.setValue('a'.repeat(component.maxNoteLength));
      component.saveNote();

      expect(service.updateNote).toHaveBeenCalledTimes(1);
    });

    it('cancelar cierra el panel sin llamar al servidor', async () => {
      service.getList.mockReturnValue(of({ items: [makeItem()], totalCount: 1 }));
      await render();

      buttonByKey('::Pantry:Note')!.click();
      await refresh();
      component.cancelNote();

      expect(component.noteEditing()).toBeNull();
      expect(service.updateNote).not.toHaveBeenCalled();
    });

    it('avisa, cierra el panel y recarga si el item ya no existe (404)', async () => {
      service.getList.mockReturnValue(of({ items: [makeItem()], totalCount: 1 }));
      service.updateNote.mockReturnValue(throwError(() => new HttpErrorResponse({ status: 404 })));
      await render();

      buttonByKey('::Pantry:Note')!.click();
      await refresh();
      component.noteControl.setValue('hola');
      component.saveNote();

      expect(toaster.warn).toHaveBeenCalledWith('::Pantry:ItemNotFound');
      expect(component.noteEditing()).toBeNull();
      expect(service.getList.mock.calls.length).toBeGreaterThanOrEqual(2);
    });

    it('muestra el mensaje del servidor ante un 400 y conserva lo escrito', async () => {
      service.getList.mockReturnValue(of({ items: [makeItem()], totalCount: 1 }));
      service.updateNote.mockReturnValue(
        throwError(
          () =>
            new HttpErrorResponse({
              status: 400,
              error: { error: { message: 'La nota no puede superar los 500 caracteres.' } },
            }),
        ),
      );
      await render();

      buttonByKey('::Pantry:Note')!.click();
      await refresh();
      component.noteControl.setValue('hola');
      component.saveNote();

      expect(toaster.error).toHaveBeenCalledWith('La nota no puede superar los 500 caracteres.');
      expect(component.noteEditing()).not.toBeNull();
      expect(component.noteControl.value).toBe('hola');
    });
  });
  describe('consumo parcial', () => {
    const openConsume = async () => {
      buttonByKey('::Pantry:Consume')!.click();
      await refresh();
    };

    it('abre el panel con toda la cantidad precargada', async () => {
      service.getList.mockReturnValue(
        of({ items: [makeItem({ quantity: 500, unit: 'g' })], totalCount: 1 }),
      );
      await render();
      await openConsume();

      expect(component.consumeEditing()?.id).toBe('item-1');
      expect(component.consumeControl.value).toBe(500);
      expect(html().querySelector('.consume-panel')).not.toBeNull();
    });

    it('consume una parte, manda la cantidad, avisa y recarga', async () => {
      service.getList.mockReturnValue(
        of({ items: [makeItem({ quantity: 500, unit: 'g' })], totalCount: 1 }),
      );
      service.consume.mockReturnValue(of(makeItem({ quantity: 300, unit: 'g' })));
      await render();
      await openConsume();

      component.consumeControl.setValue(200);
      component.saveConsume();

      expect(service.consume).toHaveBeenCalledWith(
        'item-1',
        { amount: 200 },
        { skipHandleError: true },
      );
      expect(toaster.success).toHaveBeenCalledWith(
        '::Pantry:ConsumedPartial',
        undefined,
        { messageLocalizationParams: ['200 g', '300 g'] },
      );
      expect(component.consumeEditing()).toBeNull();
      expect(service.getList.mock.calls.length).toBeGreaterThanOrEqual(2);
    });

    it('si pide todo lo que queda, manda amount nulo (consumo total)', async () => {
      service.getList.mockReturnValue(
        of({ items: [makeItem({ quantity: 500, unit: 'g' })], totalCount: 1 }),
      );
      service.consume.mockReturnValue(of(makeItem({ status: PantryItemStatus.Consumed })));
      await render();
      await openConsume();

      component.saveConsume();

      expect(service.consume).toHaveBeenCalledWith(
        'item-1',
        { amount: null },
        { skipHandleError: true },
      );
      expect(toaster.success).toHaveBeenCalledWith('::Pantry:ConsumedAll');
    });

    it('un item sin cantidad se consume completo, sin campo de cantidad', async () => {
      service.getList.mockReturnValue(
        of({ items: [makeItem({ quantity: undefined, unit: undefined })], totalCount: 1 }),
      );
      service.consume.mockReturnValue(of(makeItem({ status: PantryItemStatus.Consumed })));
      await render();
      await openConsume();

      expect(html().querySelector('#consume-amount')).toBeNull();
      expect(html().textContent).toContain('::Pantry:ConsumeWholeItem');

      component.saveConsume();

      expect(service.consume).toHaveBeenCalledWith(
        'item-1',
        { amount: null },
        { skipHandleError: true },
      );
    });

    it.each([0, -1, null])('no llama al servidor con cantidad %s', async value => {
      service.getList.mockReturnValue(
        of({ items: [makeItem({ quantity: 500, unit: 'g' })], totalCount: 1 }),
      );
      await render();
      await openConsume();

      component.consumeControl.setValue(value);
      component.saveConsume();

      expect(service.consume).not.toHaveBeenCalled();
      expect(component.consumeEditing()).not.toBeNull();
    });

    it('no llama al servidor si supera lo que queda y muestra el mensaje', async () => {
      service.getList.mockReturnValue(
        of({ items: [makeItem({ quantity: 500, unit: 'g' })], totalCount: 1 }),
      );
      await render();
      await openConsume();

      component.consumeControl.setValue(600);
      component.saveConsume();
      await refresh();

      expect(service.consume).not.toHaveBeenCalled();
      expect(html().textContent).toContain('::Pantry:ConsumeAmountTooHigh');
    });

    it('cancelar cierra el panel sin llamar al servidor', async () => {
      service.getList.mockReturnValue(of({ items: [makeItem()], totalCount: 1 }));
      await render();
      await openConsume();

      component.cancelConsume();

      expect(component.consumeEditing()).toBeNull();
      expect(service.consume).not.toHaveBeenCalled();
    });

    it('avisa, cierra el panel y recarga si el item ya no existe (404)', async () => {
      service.getList.mockReturnValue(of({ items: [makeItem()], totalCount: 1 }));
      service.consume.mockReturnValue(throwError(() => new HttpErrorResponse({ status: 404 })));
      await render();
      await openConsume();

      component.saveConsume();

      expect(toaster.warn).toHaveBeenCalledWith('::Pantry:ItemNotFound');
      expect(component.consumeEditing()).toBeNull();
      expect(service.getList.mock.calls.length).toBeGreaterThanOrEqual(2);
    });

    it('muestra el mensaje del servidor ante un 400 y deja el panel abierto', async () => {
      service.getList.mockReturnValue(of({ items: [makeItem()], totalCount: 1 }));
      service.consume.mockReturnValue(
        throwError(
          () =>
            new HttpErrorResponse({
              status: 400,
              error: { error: { message: 'No podés consumir más de lo que queda (2).' } },
            }),
        ),
      );
      await render();
      await openConsume();

      component.consumeControl.setValue(1);
      component.saveConsume();

      expect(toaster.error).toHaveBeenCalledWith('No podés consumir más de lo que queda (2).');
      expect(component.consumeEditing()).not.toBeNull();
    });
  });

  describe('insignia "usá este primero"', () => {
    const badges = () => html().querySelectorAll('.use-first-badge');

    it('aparece solo en el lote marcado', async () => {
      service.getList.mockReturnValue(
        of({
          items: [makeItem({ useFirst: true }), makeItem({ id: 'item-2', useFirst: false })],
          totalCount: 2,
        }),
      );
      await render();

      expect(badges().length).toBe(1);
      expect(badges()[0].textContent).toContain('::Pantry:UseFirst');
      expect(badges()[0].querySelector('i')).not.toBeNull();
    });

    it('no aparece si ningún lote está marcado', async () => {
      service.getList.mockReturnValue(of({ items: [makeItem()], totalCount: 1 }));
      await render();

      expect(badges().length).toBe(0);
    });

    it('convive con la insignia de vencimiento', async () => {
      service.getList.mockReturnValue(
        of({
          items: [makeItem({ useFirst: true, daysUntilExpiration: 1, isExpiringSoon: true })],
          totalCount: 1,
        }),
      );
      await render();

      expect(badges().length).toBe(1);
      expect(html().querySelectorAll('.expiry-badge').length).toBe(1);
    });
  });
  describe('advertencias por preferencias', () => {
    it('muestra siempre el aviso de que no es consejo médico', async () => {
      service.getList.mockReturnValue(of({ items: [], totalCount: 0 }));
      await render();

      expect(html().textContent).toContain('::PreferenceAlert:Disclaimer');
    });

    it('muestra la insignia en el item que contiene algo vigilado', async () => {
      service.getList.mockReturnValue(
        of({
          items: [
            makeItem({
              preferenceAlert: {
                status: PreferenceAlertStatus.Match,
                matchedAllergens: ['en:milk'],
                matchedIngredients: [],
                showAlerts: true,
              },
            }),
            makeItem({ id: 'item-2' }),
          ],
          totalCount: 2,
        }),
      );
      await render();

      expect(html().querySelectorAll('.badge.bg-danger.preference-alert').length).toBe(1);
    });

    it('muestra "no verificable" cuando faltan datos del producto', async () => {
      service.getList.mockReturnValue(
        of({
          items: [
            makeItem({
              preferenceAlert: {
                status: PreferenceAlertStatus.NotVerifiable,
                matchedAllergens: [],
                matchedIngredients: [],
                showAlerts: true,
              },
            }),
          ],
          totalCount: 1,
        }),
      );
      await render();

      expect(html().querySelectorAll('.badge.bg-warning.preference-alert').length).toBe(1);
    });

    it('con las alertas desactivadas no aparece ninguna', async () => {
      service.getList.mockReturnValue(
        of({
          items: [
            makeItem({
              preferenceAlert: {
                status: PreferenceAlertStatus.Match,
                matchedAllergens: ['en:milk'],
                matchedIngredients: [],
                showAlerts: false,
              },
            }),
          ],
          totalCount: 1,
        }),
      );
      await render();

      expect(html().querySelector('.preference-alert')).toBeNull();
    });
  });
});
