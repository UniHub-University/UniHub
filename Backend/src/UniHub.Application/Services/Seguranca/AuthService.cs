using System;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using System.Threading.Tasks;
using Google.Apis.Auth;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;
using UniHub.Domain.Entities;
using UniHub.Infrastructure.Data;

namespace UniHub.Application.Services;

public class AuthService
{
    private readonly AppDbContext _context;
    private readonly IConfiguration _config;

    public AuthService(AppDbContext context, IConfiguration config)
    {
        _context = context;
        _config = config;
    }

    public async Task<Usuario> ValidarLoginGoogleAsync(string idToken)
    {
        // Valida assinatura, expiracao E audiencia (aud): o token so e aceito
        // se foi emitido para ESTE app. Sem Audience, um id_token legitimo do
        // Google emitido para outro cliente passaria na validacao.
        var clientId = _config["GoogleAuth:ClientId"]
            ?? throw new InvalidOperationException(
                "GoogleAuth:ClientId nao configurado -- defina no appsettings/variavel de ambiente.");

        var settings = new GoogleJsonWebSignature.ValidationSettings
        {
            Audience = new[] { clientId }
        };

        var payload = await GoogleJsonWebSignature.ValidateAsync(idToken, settings);

        if (!payload.Email.EndsWith("@unifesp.br"))

        {
            throw new UnauthorizedAccessException("Acesso negado. Utilize seu e-mail @unifesp.br.");
        }

        var usuario = await _context.Usuarios.FirstOrDefaultAsync(u => u.EmailInstitucional == payload.Email);

        if (usuario == null)
        {
            usuario = new Usuario
            {
                EmailInstitucional = payload.Email,
                NomeCompleto = payload.Name,
                GoogleId = payload.Subject,
                FotoPerfilUrl = payload.Picture ?? string.Empty
            };

            _context.Usuarios.Add(usuario);
            await _context.SaveChangesAsync();
        }

        if (!usuario.IsActive)
        {
            throw new UnauthorizedAccessException("Sua conta está suspensa. Procure a administração.");
        }
        
        return usuario;
    }

    // NOVO MÉTODO: Cria o token oficial do UniHub usando os dados do appsettings.json
    public string GerarTokenJwt(Usuario usuario)
    {
        var jwtSettings = _config.GetSection("JwtSettings");
        var secretKey = Encoding.UTF8.GetBytes(jwtSettings["SecureKey"]!);

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, usuario.Id.ToString()),
            new Claim(JwtRegisteredClaimNames.Email, usuario.EmailInstitucional),
            new Claim(JwtRegisteredClaimNames.Name, usuario.NomeCompleto),
            new Claim("role", usuario.RoleEfetivo.ToString())

        };

        var key = new SymmetricSecurityKey(secretKey);
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        // Tempo de expiração configurável via appsettings.json.
        // Se não vier configurado, usa 120 minutos como padrão.
        var minutosExpiracao = jwtSettings.GetValue<int?>("MinutosExpiracao") ?? 120;

        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Subject = new ClaimsIdentity(claims),
            Expires = DateTime.UtcNow.AddMinutes(minutosExpiracao),
            Issuer = jwtSettings["Issuer"],
            Audience = jwtSettings["Audience"],
            SigningCredentials = credentials
        };

        var tokenHandler = new JwtSecurityTokenHandler();
        var token = tokenHandler.CreateToken(tokenDescriptor);

        return tokenHandler.WriteToken(token);
    }
}