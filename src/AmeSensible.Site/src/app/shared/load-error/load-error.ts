import { HttpErrorResponse } from '@angular/common/http';
import { ChangeDetectionStrategy, Component, computed, effect, inject, input } from '@angular/core';
import { TranslatePipe } from '@ngx-translate/core';
import { ApiResource } from '../../core/api/api-resource';
import { SeoService } from '../../core/seo/seo.service';

/** Shown instead of a content that could not be loaded: never let the user believe that there is nothing. */
@Component({
  selector: 'ams-load-error',
  imports: [TranslatePipe],
  changeDetection: ChangeDetectionStrategy.Eager,
  templateUrl: './load-error.html',
})
export class LoadError {
  readonly resource = input.required<Pick<ApiResource<unknown>, 'error' | 'reload'>>();
  /** Translation key used when the content does not exist (404): trying again is useless. */
  readonly notFound = input<string>();

  protected readonly missing = computed(() => {
    // Angular wraps what is not an `Error`, as HTTP failures are.
    const error: unknown = this.resource().error();
    const cause = error instanceof HttpErrorResponse ? error : (error as Error | undefined)?.cause;
    return !!this.notFound() && cause instanceof HttpErrorResponse && cause.status === 404;
  });

  constructor() {
    const seo = inject(SeoService);
    effect(() => seo.setMissing(this.missing()));
  }
}
