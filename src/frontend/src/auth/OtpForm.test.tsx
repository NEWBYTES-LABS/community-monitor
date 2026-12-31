import { describe, expect, it, vi, beforeEach } from 'vitest';
import { render, screen, fireEvent, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';

import '../i18n';
import { OtpForm } from './OtpForm';
import { LEGAL_VERSION } from './AuthForms';
import { apiFetch } from '../api/client';

vi.mock('../api/client', () => ({
  apiFetch: vi.fn(),
  ApiError: class ApiError extends Error {
    constructor(
      public status: number,
      message: string,
    ) {
      super(message);
    }
  },
}));

const mockLoginWithToken = vi.fn();
vi.mock('./auth-context', () => ({
  useAuth: () => ({
    loginWithToken: mockLoginWithToken,
  }),
}));

vi.mock('../components/AcceptTerms', () => ({
  AcceptTerms: () => <span>Terms and Privacy</span>,
}));

describe('OtpForm', () => {
  beforeEach(() => {
    vi.clearAllMocks();
  });

  describe('WhatsApp input', () => {
    it('has no placeholder attribute and enforces 10 digits validation', async () => {
      render(<OtpForm onSuccess={vi.fn()} />);

      const phoneInput = screen.getByRole('textbox', {
        name: /whatsapp/i,
      }) as HTMLInputElement;

      // Check placeholder is removed
      expect(phoneInput).not.toHaveAttribute('placeholder');

      // Check attributes
      expect(phoneInput).toHaveAttribute('type', 'tel');
      expect(phoneInput).toHaveAttribute('inputmode', 'numeric');
      expect(phoneInput).toHaveAttribute('maxlength', '10');

      const submitButton = screen.getByRole('button', {
        name: /enviar código|send/i,
      });
      const checkbox = screen.getByRole('checkbox');

      // Button is disabled initially
      expect(submitButton).toBeDisabled();

      // Checkbox checked without 10 digits -> still disabled
      await userEvent.click(checkbox);
      expect(submitButton).toBeDisabled();

      // Enter fewer than 10 digits (e.g. 9 digits)
      await userEvent.type(phoneInput, '871123456');
      expect(phoneInput.value).toBe('871123456');
      expect(submitButton).toBeDisabled();

      // Type 10th digit
      await userEvent.type(phoneInput, '7');
      expect(phoneInput.value).toBe('8711234567');
      expect(submitButton).toBeEnabled();

      // Non-digits are ignored
      await userEvent.type(phoneInput, 'abc');
      expect(phoneInput.value).toBe('8711234567');
    });

    it('strips Mexican country code (+52) when pasted', async () => {
      render(<OtpForm onSuccess={vi.fn()} />);

      const phoneInput = screen.getByRole('textbox', {
        name: /whatsapp/i,
      }) as HTMLInputElement;

      fireEvent.change(phoneInput, { target: { value: '+52 871 123 4567' } });
      expect(phoneInput.value).toBe('8711234567');
    });
  });

  describe('OTP code inputs', () => {
    const setupOtpSent = async () => {
      (apiFetch as ReturnType<typeof vi.fn>).mockResolvedValueOnce({
        status: 'sent',
      });

      render(<OtpForm onSuccess={vi.fn()} />);

      const phoneInput = screen.getByRole('textbox', { name: /whatsapp/i });
      const checkbox = screen.getByRole('checkbox');
      const submitButton = screen.getByRole('button', {
        name: /enviar código|send/i,
      });

      await userEvent.type(phoneInput, '8711234567');
      await userEvent.click(checkbox);
      await userEvent.click(submitButton);

      await waitFor(() => {
        expect(screen.getByRole('group')).toBeInTheDocument();
      });
    };

    it('renders 6 separated OTP inputs and autofocuses the first', async () => {
      await setupOtpSent();

      const otpGroup = screen.getByRole('group');
      const inputs = otpGroup.querySelectorAll('input.otp-digit');
      expect(inputs).toHaveLength(6);

      // Verify the first input is focused
      expect(document.activeElement).toBe(inputs[0]);
    });

    it('advances focus to next input as digits are typed', async () => {
      await setupOtpSent();

      const inputs = screen.getByRole('group').querySelectorAll('input.otp-digit');

      fireEvent.change(inputs[0], { target: { value: '1' } });
      expect(inputs[0]).toHaveValue('1');
      expect(document.activeElement).toBe(inputs[1]);

      fireEvent.change(inputs[1], { target: { value: '2' } });
      expect(inputs[1]).toHaveValue('2');
      expect(document.activeElement).toBe(inputs[2]);
    });

    it('handles backspace to clear previous input when current is empty', async () => {
      await setupOtpSent();

      const inputs = screen.getByRole('group').querySelectorAll('input.otp-digit');

      fireEvent.change(inputs[0], { target: { value: '1' } });
      expect(document.activeElement).toBe(inputs[1]);

      // Backspace in empty box 1 moves focus to box 0 and clears it
      fireEvent.keyDown(inputs[1], { key: 'Backspace' });
      expect(document.activeElement).toBe(inputs[0]);
      expect(inputs[0]).toHaveValue('');
    });

    it('handles paste across all separated inputs', async () => {
      await setupOtpSent();

      const inputs = screen.getByRole('group').querySelectorAll('input.otp-digit');

      fireEvent.paste(inputs[0], {
        clipboardData: {
          getData: () => '654321',
        },
      });

      expect(inputs[0]).toHaveValue('6');
      expect(inputs[1]).toHaveValue('5');
      expect(inputs[2]).toHaveValue('4');
      expect(inputs[3]).toHaveValue('3');
      expect(inputs[4]).toHaveValue('2');
      expect(inputs[5]).toHaveValue('1');

      const verifyButton = screen.getByRole('button', {
        name: /verificar|verify/i,
      });
      expect(verifyButton).toBeEnabled();
    });

    it('submits 6-digit code on verify', async () => {
      const onSuccess = vi.fn();
      (apiFetch as ReturnType<typeof vi.fn>).mockResolvedValueOnce({
        status: 'sent',
      });
      (apiFetch as ReturnType<typeof vi.fn>).mockResolvedValueOnce({
        token: 'mock-token',
        refreshToken: 'mock-refresh',
      });

      render(<OtpForm onSuccess={onSuccess} />);

      await userEvent.type(screen.getByRole('textbox', { name: /whatsapp/i }), '8711234567');
      await userEvent.click(screen.getByRole('checkbox'));
      await userEvent.click(screen.getByRole('button', { name: /enviar código|send/i }));

      await waitFor(() => {
        expect(screen.getByRole('group')).toBeInTheDocument();
      });

      const inputs = screen.getByRole('group').querySelectorAll('input.otp-digit');

      fireEvent.paste(inputs[0], {
        clipboardData: {
          getData: () => '123456',
        },
      });

      const verifyButton = screen.getByRole('button', {
        name: /verificar|verify/i,
      });
      await userEvent.click(verifyButton);

      await waitFor(() => {
        expect(apiFetch).toHaveBeenCalledWith('/auth/otp/verify', {
          method: 'POST',
          body: JSON.stringify({
            phone: '8711234567',
            code: '123456',
            termsVersion: LEGAL_VERSION,
            privacyVersion: LEGAL_VERSION,
          }),
        });
        expect(mockLoginWithToken).toHaveBeenCalledWith('mock-token', 'mock-refresh');
        expect(onSuccess).toHaveBeenCalled();
      });
    });
  });
});
