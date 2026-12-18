import { HttpErrorResponse } from '@angular/common/http';
import { Pipe, PipeTransform } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { LocalizationPipe } from '@abp/ng.core';
import { Confirmation, ConfirmationService, ToasterService } from '@abp/ng.theme.shared';
import { Subject, of, throwError } from 'rxjs';
import { vi } from 'vitest';
import { HouseholdMemberDto, HouseholdMemberService } from '../proxy/household-members';
import { HouseholdComponent } from './household.component';
import { MAX_MEMBERS } from './household.constants';

// Reemplaza al pipe de localización: devuelve la clave tal cual, así no depende del backend.
@Pipe({ name: 'abpLocalization', standalone: true })
class FakeLocalizationPipe implements PipeTransform {
  transform(value: unknown, ..._args: unknown[]): string {
    return String(value);
  }
}

const makeMember = (overrides: Partial<HouseholdMemberDto> = {}): HouseholdMemberDto => ({
  id: '1',
  name: 'Lucas',
  allergens: ['en:gluten'],
  ingredients: [],
  ...overrides,
});

describe('HouseholdComponent', () => {
  let fixture: ComponentFixture<HouseholdComponent>;
  let component: HouseholdComponent;

  const service = {
    getList: vi.fn(),
    create: vi.fn(),
    update: vi.fn(),
    delete: vi.fn(),
  };
  const toaster = { success: vi.fn(), warn: vi.fn(), error: vi.fn() };
  const confirmation = { warn: vi.fn() };

  beforeEach(() => {
    vi.resetAllMocks();

    TestBed.configureTestingModule({
      imports: [HouseholdComponent],
      providers: [
        { provide: HouseholdMemberService, useValue: service },
        { provide: ToasterService, useValue: toaster },
        { provide: ConfirmationService, useValue: confirmation },
      ],
    });
    TestBed.overrideComponent(HouseholdComponent, {
      remove: { imports: [LocalizationPipe] },
      add: { imports: [FakeLocalizationPipe] },
    });
  });

  function render(): void {
    fixture = TestBed.createComponent(HouseholdComponent);
    component = fixture.componentInstance;
    fixture.detectChanges();
  }

  const html = () => fixture.nativeElement as HTMLElement;

  const buttonByKey = (key: string): HTMLButtonElement | undefined =>
    Array.from(html().querySelectorAll('button')).find(b => b.textContent?.includes(key));

  const listOf = (...items: HouseholdMemberDto[]) => of({ items });

  it('muestra el estado de carga mientras espera al backend', () => {
    service.getList.mockReturnValue(new Subject());
    render();

    expect(html().querySelector('.spinner-border')).not.toBeNull();
    expect(html().querySelector('.household-member')).toBeNull();
  });

  it('muestra el error y permite reintentar', () => {
    service.getList.mockReturnValue(throwError(() => new HttpErrorResponse({ status: 500 })));
    render();

    expect(html().querySelector('.alert-danger')).not.toBeNull();

    service.getList.mockReturnValue(listOf());
    buttonByKey('::Preferences:Retry')!.click();
    fixture.detectChanges();

    expect(html().querySelector('.alert-danger')).toBeNull();
    expect(html().querySelector('.household-empty')).not.toBeNull();
  });

  it('muestra el estado vacío cuando no hay integrantes', () => {
    service.getList.mockReturnValue(listOf());
    render();

    expect(html().textContent).toContain('::Household:Empty');
    expect(buttonByKey('::Household:AddMember')).toBeDefined();
  });

  it('lista a los integrantes con sus alérgenos e ingredientes', () => {
    service.getList.mockReturnValue(
      listOf(
        makeMember({ id: '2', name: 'Lucas', allergens: ['en:gluten'], ingredients: ['azúcar'] }),
        makeMember({ id: '3', name: 'Ana', allergens: [], ingredients: [] }),
      ),
    );
    render();

    const cards = html().querySelectorAll('.household-member');
    expect(cards.length).toBe(2);
    // Ordenados por nombre: Ana primero.
    expect(cards[0].textContent).toContain('Ana');
    expect(cards[0].textContent).toContain('::Household:NoAllergens');
    expect(cards[1].textContent).toContain('Lucas');
    expect(cards[1].textContent).toContain('::Preferences:Allergen:Gluten');
    expect(cards[1].textContent).toContain('azúcar');
  });

  it('da de alta un integrante con el nombre y las listas normalizadas', () => {
    service.getList.mockReturnValue(listOf());
    service.create.mockReturnValue(
      of(makeMember({ id: '9', name: 'Ana', allergens: ['en:milk'], ingredients: ['azúcar'] })),
    );
    render();

    component.startCreate();
    component.form.controls.name.setValue('  Ana ');
    component.toggleAllergen('en:milk', true);
    component.newIngredient.setValue('  Azúcar ');
    component.addIngredient();
    component.save();
    fixture.detectChanges();

    expect(service.create).toHaveBeenCalledWith(
      { name: 'Ana', allergens: ['en:milk'], ingredients: ['azúcar'] },
      { skipHandleError: true },
    );
    expect(toaster.success).toHaveBeenCalledWith('::Household:Saved');
    expect(component.members().length).toBe(1);
    expect(component.formOpen()).toBe(false);
    expect(html().querySelectorAll('.household-member').length).toBe(1);
  });

  it('no envía un nombre vacío y avisa', () => {
    service.getList.mockReturnValue(listOf());
    render();

    component.startCreate();
    component.form.controls.name.setValue('   ');
    component.save();
    fixture.detectChanges();

    expect(service.create).not.toHaveBeenCalled();
    expect(html().textContent).toContain('::Household:NameInvalid');
  });

  it('edita un integrante con lo que ya tenía cargado', () => {
    const lucas = makeMember({ id: '5', allergens: ['en:gluten'], ingredients: ['sal'] });
    service.getList.mockReturnValue(listOf(lucas));
    service.update.mockReturnValue(
      of(makeMember({ id: '5', name: 'Lucas M', allergens: ['en:gluten', 'en:milk'] })),
    );
    render();

    component.startEdit(lucas);
    expect(component.form.controls.name.value).toBe('Lucas');
    expect(component.form.controls.ingredients.value).toEqual(['sal']);

    component.form.controls.name.setValue('Lucas M');
    component.toggleAllergen('en:milk', true);
    component.save();

    expect(service.update).toHaveBeenCalledWith(
      '5',
      { name: 'Lucas M', allergens: ['en:gluten', 'en:milk'], ingredients: ['sal'] },
      { skipHandleError: true },
    );
    expect(component.members()[0].name).toBe('Lucas M');
  });

  it('elimina a un integrante solo si se confirma', () => {
    const lucas = makeMember({ id: '5' });
    service.getList.mockReturnValue(listOf(lucas));
    service.delete.mockReturnValue(of(undefined));
    render();

    confirmation.warn.mockReturnValue(of(Confirmation.Status.reject));
    component.remove(lucas);
    expect(service.delete).not.toHaveBeenCalled();

    confirmation.warn.mockReturnValue(of(Confirmation.Status.confirm));
    component.remove(lucas);

    expect(service.delete).toHaveBeenCalledWith('5', { skipHandleError: true });
    expect(component.members().length).toBe(0);
    expect(toaster.success).toHaveBeenCalledWith('::Household:Deleted');
  });

  it('con el máximo de integrantes no deja agregar más y lo avisa', () => {
    const members = Array.from({ length: MAX_MEMBERS }, (_, i) =>
      makeMember({ id: `${i}`, name: `Integrante ${i}` }),
    );
    service.getList.mockReturnValue(of({ items: members }));
    render();

    expect(component.canAdd()).toBe(false);
    expect(buttonByKey('::Household:AddMember')).toBeUndefined();
    expect(html().querySelector('.household-full')).not.toBeNull();
  });

  it('muestra el mensaje del servidor si rechaza los datos (400) y conserva el formulario', () => {
    service.getList.mockReturnValue(listOf());
    service.create.mockReturnValue(
      throwError(
        () =>
          new HttpErrorResponse({
            status: 400,
            error: { error: { message: 'Ya tenés un integrante con ese nombre.' } },
          }),
      ),
    );
    render();

    component.startCreate();
    component.form.controls.name.setValue('Lucas');
    component.save();

    expect(toaster.error).toHaveBeenCalledWith('Ya tenés un integrante con ese nombre.');
    expect(component.formOpen()).toBe(true);
    expect(component.form.controls.name.value).toBe('Lucas');
  });

  it('si el integrante ya no existe (404) avisa y recarga la lista', () => {
    const lucas = makeMember({ id: '5' });
    service.getList.mockReturnValue(listOf(lucas));
    service.update.mockReturnValue(throwError(() => new HttpErrorResponse({ status: 404 })));
    render();

    component.startEdit(lucas);
    component.save();

    expect(toaster.warn).toHaveBeenCalledWith('::Household:NotFound');
    expect(service.getList).toHaveBeenCalledTimes(2);
    expect(component.formOpen()).toBe(false);
  });

  it('muestra un mensaje genérico si falla el guardado por otro motivo', () => {
    service.getList.mockReturnValue(listOf());
    service.create.mockReturnValue(throwError(() => new HttpErrorResponse({ status: 500 })));
    render();

    component.startCreate();
    component.form.controls.name.setValue('Ana');
    component.save();

    expect(toaster.error).toHaveBeenCalledWith('::Household:SaveError');
  });
});
