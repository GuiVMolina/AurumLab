using AurumLab.Data;
using AurumLab.Models;
using Microsoft.AspNetCore.Mvc;
using Sistema_Login.Services;

namespace AurumLab.Controllers
{
    public class PerfilController : Controller
    {
        private readonly AppDbContext _context;

        public PerfilController(AppDbContext context)
        {
            _context = context;
        }

        // GET tela de perfil
        public IActionResult Index()
        {
            int? usuarioId = HttpContext.Session.GetInt32("UsuarioId");

            if (usuarioId == null)
            {
                return RedirectToAction("Index", "Login");
            }

            // Pega os dados do usuário logado na sessão pelo id
            var usuario = _context.Usuarios.FirstOrDefault(u => u.IdUsuario == usuarioId);

            var ViewModel = new PerfilViewModel
            {
                IdUsuario = usuario.IdUsuario,
                NomeCompleto = usuario.NomeCompleto,
                NomeUsuario = usuario?.NomeUsuario ?? "Usuário",
                Email = usuario.Email,
                RegraId = usuario.RegraId,

                // Listando as regras que existem dentro da tabela
                // RegraPerfil para mostrar dentro do select
                Regras = _context.RegraPerfils.ToList(),

                // Se existir foto, converte a foto para string
                FotoBase64 = usuario.Foto != null
                    ? Convert.ToBase64String(usuario.Foto)
                    : null
            };

            return View(ViewModel);

        }
        // POST para salvar dados de texto do perfil
        [HttpPost]
        public IActionResult Index(PerfilViewModel model)
        {
            var usuario = _context.Usuarios.FirstOrDefault(u => u.IdUsuario == model.IdUsuario);

            if (usuario == null)
            {
                return RedirectToAction("Index", "Login");
            }

            if (!string.IsNullOrWhiteSpace(model.NovaSenha))
            {
                if (model.NovaSenha != model.ConfirmarSenha)
                {
                    ViewBag.Erro = "As senhas não são iguais.";

                    // Quando o POST dá erro, volta para View, a lista de regras não vem preenchida
                    // Por causa que ela é um SELECT com a lista de regras que estamos puxando do banco
                    model.Regras = _context.RegraPerfils.ToList();
                    return View(model);
                }
                usuario.Senha = HashService.GerarHashBytes(model.NovaSenha);
            }

            // Atualizar restante dos dados
            usuario.NomeCompleto = model.NomeCompleto;
            usuario.NomeUsuario = model.NomeUsuario;
            usuario.Email = model.Email;
            usuario.RegraId = model.RegraId;

            _context.SaveChangesAsync();

            // ViewBag morre no RedirectToAction
            // Usamos o TempData que sobrevive ao redirecionamento
            TempData["Sucesso"] = "Perfil atualizado com sucesso!";
            return RedirectToAction("Index");


        }
        // POST para salvar a foto do perfil
        [HttpPost]
        public IActionResult AtualizarFoto(int IdUsuario, IFormFile Foto)
        {
            // IFormFile representa um arquivo enviado pelo formulário HTML
            // Quando o formulário é enviado, o navegador envia o arquivo e
            // o MVC converte para um objeto IFormFile
            
            if (Foto == null || Foto.Length == 0)
            {
                return RedirectToAction("Index");
            }

            var usuario = _context.Usuarios.FirstOrDefault(u => u.IdUsuario == IdUsuario);

            if (usuario == null)
            {
                return RedirectToAction("Index", "Login");
            }

            using (var ms = new MemoryStream())
            {
                Foto.CopyTo(ms);

                // Salva como VARBINARY(MAX), até 2GB, no banco
                usuario.Foto = ms.ToArray();
            }

            _context.SaveChangesAsync();

            TempData["Sucesso"] = "Foto atualizada com sucesso!";
            return RedirectToAction("Index");
        }
    }
}