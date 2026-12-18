import { ChangeDetectionStrategy, Component } from '@angular/core';
import { LocalizationPipe } from '@abp/ng.core';

@Component({
  selector: 'abp-footer',
  imports: [LocalizationPipe],
  changeDetection: ChangeDetectionStrategy.Eager,
  template: `
    <div class="lpx-footbar-container end-0">
      <div class="lpx-footbar">
        <div class="lpx-footbar-copyright footer-source">
          <span>{{ currentYear }}© SmartPantry · </span>
          <span>{{ '::Footer:DataSource' | abpLocalization }}</span>
          <a href="https://world.openfoodfacts.org/" target="_blank" rel="noopener noreferrer">Open Food Facts</a>
        </div>
        <div class="lpx-footbar-solo-links footer-notice">
          <span>{{ '::Footer:NoMedicalAdvice' | abpLocalization }}</span>
        </div>
      </div>
    </div>
  `,
  styles: [
    `
      .lpx-footbar {
        flex-wrap: wrap;
        row-gap: 0.25rem;
      }
      .footer-source,
      .footer-notice {
        font-size: 0.75rem;
      }
    `,
  ],
})
export class FooterComponent {
  currentYear = new Date().getFullYear();
}