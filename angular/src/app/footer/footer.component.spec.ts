import { Pipe, PipeTransform } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { LocalizationPipe } from '@abp/ng.core';
import { FooterComponent } from './footer.component';

@Pipe({ name: 'abpLocalization' })
class FakeLocalizationPipe implements PipeTransform {
  transform(value: string): string {
    return value;
  }
}

describe('FooterComponent', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [FooterComponent],
    })
      .overrideComponent(FooterComponent, {
        remove: { imports: [LocalizationPipe] },
        add: { imports: [FakeLocalizationPipe] },
      })
      .compileComponents();
  });

  it('muestra la leyenda de la fuente de datos', () => {
    const fixture = TestBed.createComponent(FooterComponent);
    fixture.detectChanges();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('::Footer:DataSource');
  });

  it('enlaza a Open Food Facts en una pestaña nueva', () => {
    const fixture = TestBed.createComponent(FooterComponent);
    fixture.detectChanges();

    const link = (fixture.nativeElement as HTMLElement).querySelector('a') as HTMLAnchorElement;
    expect(link.textContent).toContain('Open Food Facts');
    expect(link.href).toContain('openfoodfacts.org');
    expect(link.target).toBe('_blank');
  });

  it('muestra el aviso de que no reemplaza el consejo médico', () => {
    const fixture = TestBed.createComponent(FooterComponent);
    fixture.detectChanges();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain('::Footer:NoMedicalAdvice');
  });

  it('muestra el año actual', () => {
    const fixture = TestBed.createComponent(FooterComponent);
    fixture.detectChanges();

    const text = (fixture.nativeElement as HTMLElement).textContent ?? '';
    expect(text).toContain(String(new Date().getFullYear()));
  });
});