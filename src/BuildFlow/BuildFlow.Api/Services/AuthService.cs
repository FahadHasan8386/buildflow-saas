using BuildFlow.Api.Domain.Entities;
using BuildFlow.Api.Interfaces.Data;
using BuildFlow.Api.Interfaces.Repositories;
using BuildFlow.Api.Interfaces.Security;
using BuildFlow.Api.Interfaces.Services;
using BuildFlow.Shared.Requests;
using BuildFlow.Shared.Response;
using Microsoft.AspNetCore.Connections;

namespace BuildFlow.Api.Services
{
    public class AuthService : IAuthService
    {
        private readonly IUserRepository _userRepository;
        private readonly IAuthSessionRepository _authSessionRepository;
        private readonly IPasswordHasher _passwordHasher;
        private readonly IJwtTokenService _jwtTokenService;
        private readonly IRefreshTokenService _refreshTokenService;
        private readonly IDbConnectionFactory _dbConnectionFactory;
        private readonly IConfiguration _configuration;

        public AuthService(
            IUserRepository userRepository,
            IAuthSessionRepository authSessionRepository,
            IPasswordHasher passwordHasher,
            IJwtTokenService jwtTokenService,
            IRefreshTokenService refreshTokenService,
            IDbConnectionFactory dbConnectionFactory,
            IConfiguration configuration)
        {
            _userRepository = userRepository;
            _authSessionRepository = authSessionRepository;
            _passwordHasher = passwordHasher;
            _jwtTokenService = jwtTokenService;
            _refreshTokenService = refreshTokenService;
            _dbConnectionFactory = dbConnectionFactory;
            _configuration = configuration;
        }


        public async Task<ApiResponse<string>> RegisterAsync(RegisterRequest request)
        {
            var email = request.Email.Trim().ToLowerInvariant();
            if(await _userRepository.ExistsByEmailAsync(email))
            {
                return new ApiResponse<string>
                {
                    Success = false,
                    Message = "Email is already registered."
                };
            }

            var user = new User
            {
                FirstName = request.FirstName.Trim(),
                LastName = request.LastName.Trim(),
                Email = email,
                PasswordHash = _passwordHasher.HashPassword(request.Password),
                IsActive = true
            };
            await _userRepository.CreateAsync(user);
            return ApiResponse<string>.SuccessResponse("User registered successfully.");
        }

        public async Task<ApiResponse<AuthResponse>> LoginAsync(LoginRequest request , string? deviceInfo = null ,string? ipAddress = null)
        {
            var email = request.Email.Trim().ToLowerInvariant();
            var user = await _userRepository.GetByEmailAsync(email);
            
            if(user is null || !_passwordHasher.VerifyPassword(request.Password , user.PasswordHash))
            {
                 return ApiResponse<AuthResponse>.FailureResponse("Invalid email or password.");
            }

            if(!user.IsActive)
            {
                return ApiResponse<AuthResponse>.FailureResponse("User account is inactive.");
            }
            
            var refreshToken = _refreshTokenService.GenerateRefreshToken();
            var refreshTokenHash = _refreshTokenService.HashToken(refreshToken);
            var refreshExpiryDays = Convert.ToDouble(_configuration["Jwt:RefreshTokenExpiryDays"] ?? "7");

            var session = new AuthSession
            {
                UserId = user.Id,
                RefreshTokenHash = refreshTokenHash,
                DeviceInfo = deviceInfo,
                IpAddress = ipAddress,
                ExpiresAt = DateTime.UtcNow.AddDays(refreshExpiryDays)
            };

            var sessionId = await _authSessionRepository.CreateAsync(session);
            var accessToken = _jwtTokenService.GenerateAccessToken(user, sessionId);
            var accessExpiryMinutes = Convert.ToDouble(_configuration["Jwt:AccessTokenExpiryMinutes"] ?? "15");

            var response = new AuthResponse
            {
                UserId = user.Id,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email,
                AccessToken = accessToken,
                RefreshToken = refreshToken,
                AccessTokenExpiresAt = DateTime.UtcNow.AddMinutes(accessExpiryMinutes)
            };

            return ApiResponse<AuthResponse>.SuccessResponse("Login successful.", response);
        }

        public async Task<ApiResponse<AuthResponse>> RefreshTokenAsync(string refreshToken, string? deviceInfo = null, string? ipAddress = null)
        {
            if (string.IsNullOrWhiteSpace(refreshToken))
            {
                return ApiResponse<AuthResponse>.FailureResponse("Invalid refresh token.");
            }

            var tokenHash = _refreshTokenService.HashToken(refreshToken);
            var existingSession = await _authSessionRepository.GetByRefreshTokenHashAsync(tokenHash);

            if (existingSession is null)
            {
                return ApiResponse<AuthResponse>.FailureResponse("Invalid refresh token.");
            }

            if (existingSession.IsRevoked)
            {
                await _authSessionRepository.RevokeAllByUserIdAsync(existingSession.UserId);
                return ApiResponse<AuthResponse>.FailureResponse("Token reuse detected. All sessions revoked for security.");
            }

            if (existingSession.IsExpired)
            {
                return ApiResponse<AuthResponse>.FailureResponse("Session expired. Please login again.");
            }

            var user = await _userRepository.GetByIdAsync(existingSession.UserId);
            if (user is null || !user.IsActive)
            {
                return ApiResponse<AuthResponse>.FailureResponse("User account is inactive or not found.");
            }

            var newRawRefreshToken = _refreshTokenService.GenerateRefreshToken();
            var newRefreshTokenHash = _refreshTokenService.HashToken(newRawRefreshToken);
            var refreshExpiryDays = Convert.ToDouble(_configuration["Jwt:RefreshTokenExpiryDays"] ?? "7");

            var newSession = new AuthSession
            {
                UserId = user.Id,
                RefreshTokenHash = newRefreshTokenHash,
                DeviceInfo = deviceInfo ?? existingSession.DeviceInfo,
                IpAddress = ipAddress ?? existingSession.IpAddress,
                ExpiresAt = DateTime.UtcNow.AddDays(refreshExpiryDays)
            };

            long newSessionId;
            using (var connection = _dbConnectionFactory.CreateConnection())
            {
                connection.Open();
                using var transaction = connection.BeginTransaction();
                try
                {
                    await _authSessionRepository.RevokeAsync(existingSession.Id, connection, transaction);
                    newSessionId = await _authSessionRepository.CreateAsync(newSession, connection, transaction);
                    transaction.Commit();
                }
                catch
                {
                    transaction.Rollback();
                    throw;
                }
            }

            var newAccessToken = _jwtTokenService.GenerateAccessToken(user, newSessionId);
            var accessExpiryMinutes = Convert.ToDouble(_configuration["Jwt:AccessTokenExpiryMinutes"] ?? "15");

            var response = new AuthResponse
            {
                UserId = user.Id,
                FirstName = user.FirstName,
                LastName = user.LastName,
                Email = user.Email,
                AccessToken = newAccessToken,
                RefreshToken = newRawRefreshToken,
                AccessTokenExpiresAt = DateTime.UtcNow.AddMinutes(accessExpiryMinutes)
            };

            return ApiResponse<AuthResponse>.SuccessResponse("Token refreshed successfully.", response);
        }

        public async Task<ApiResponse<string>> LogoutAsync(string refreshToken)
        {
            if (string.IsNullOrWhiteSpace(refreshToken))
            {
                return ApiResponse<string>.FailureResponse("Invalid refresh token.");
            }

            var tokenHash = _refreshTokenService.HashToken(refreshToken);
            var session = await _authSessionRepository.GetByRefreshTokenHashAsync(tokenHash);

            if (session is not null && !session.IsRevoked)
            {
                await _authSessionRepository.RevokeAsync(session.Id);
            }

            return ApiResponse<string>.SuccessResponse("Logged out successfully.");
        }

        public async Task<ApiResponse<IEnumerable<AuthSessionResponse>>> GetActiveSessionsAsync(long userId, long currentSessionId)
        {
            var sessions = await _authSessionRepository.GetActiveSessionsByUserIdAsync(userId);
            var result = sessions.Select(s => new AuthSessionResponse
            {
                Id = s.Id,
                DeviceInfo = s.DeviceInfo ?? "Unknown Device",
                IpAddress = s.IpAddress ?? "Unknown IP",
                CreatedAt = s.CreatedAt,
                ExpiresAt = s.ExpiresAt,
                IsCurrent = s.Id == currentSessionId
            });

            return ApiResponse<IEnumerable<AuthSessionResponse>>.SuccessResponse("Active sessions retrieved.", result);
        }

        public async Task<ApiResponse<string>> RevokeSessionAsync(long userId, long sessionId)
        {
            var session = await _authSessionRepository.GetByIdAsync(sessionId);
            if (session is null || session.UserId != userId)
            {
                return ApiResponse<string>.FailureResponse("Session not found.");
            }

            await _authSessionRepository.RevokeAsync(sessionId);
            return ApiResponse<string>.SuccessResponse("Session revoked successfully.");
        }

        public async Task<ApiResponse<string>> RevokeAllOtherSessionsAsync(long userId, long currentSessionId)
        {
            await _authSessionRepository.RevokeAllByUserIdAsync(userId, currentSessionId);
            return ApiResponse<string>.SuccessResponse("All other sessions have been logged out.");
        }

    }
}
