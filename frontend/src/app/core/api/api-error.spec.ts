import { HttpErrorResponse } from '@angular/common/http';
import { FormControl, FormGroup } from '@angular/forms';
import { toApiError } from './api-error';
import { applyServerErrors } from './form-errors';

describe('toApiError', () => {
  it('reads ValidationProblemDetails field errors', () => {
    const error = toApiError(
      new HttpErrorResponse({
        status: 400,
        error: {
          title: 'Dados inválidos.',
          code: 'Validation',
          errors: { Email: ['Informe um e-mail válido.'], password: ['Curta.', 'Sem números.'] },
        },
      }),
    );
    expect(error.code).toBe('Validation');
    expect(error.fieldErrors).toEqual({
      email: 'Informe um e-mail válido.',
      password: 'Curta. Sem números.',
    });
  });

  it('uses the API message for business errors', () => {
    const error = toApiError(
      new HttpErrorResponse({
        status: 401,
        error: { title: 'E-mail ou senha inválidos.', code: 'Auth.InvalidCredentials' },
      }),
    );
    expect(error.message).toBe('E-mail ou senha inválidos.');
    expect(error.fieldErrors).toEqual({});
  });

  it('explains connection failures', () => {
    expect(toApiError(new HttpErrorResponse({ status: 0 })).message).toContain(
      'conectar ao servidor',
    );
  });
});

describe('applyServerErrors', () => {
  it('marks the matching controls', () => {
    const form = new FormGroup({ email: new FormControl('') });
    const applied = applyServerErrors(form, {
      status: 409,
      message: 'x',
      fieldErrors: { email: 'Já cadastrado.' },
    });
    expect(applied).toBe(true);
    expect(form.controls.email.errors).toEqual({ server: 'Já cadastrado.' });
  });
});
