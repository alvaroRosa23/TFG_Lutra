using System;
using System.Linq;
using System.Threading.Tasks;
using UnityEngine;
using Lutra.Core.Data.Models;
using Lutra.Core.Systems;

namespace Lutra.Core.Data.Persistence
{
    /// <summary>DataRepository · perfil.</summary>
    public partial class DataRepository
    {
        public async Task<UserProfile> GetUserProfile()
        {
            try
            {
                return await _db.Table<UserProfile>().FirstOrDefaultAsync();
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DataRepository] GetUserProfile: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Guarda el perfil. Al actualizar se conservan las monedas de la BD: solo cambian con
        /// AddCoins/SpendCoins/SetCoins, así un perfil leído antes de sumar monedas no las pisa.
        /// </summary>
        public async Task SaveUserProfile(UserProfile profile, bool sync = true)
        {
            try
            {
                if (profile.Id == 0)
                {
                    await _db.InsertAsync(profile);
                }
                else
                {
                    var current = await _db.Table<UserProfile>().Where(p => p.Id == profile.Id).FirstOrDefaultAsync();
                    if (current != null) profile.Coins = current.Coins;
                    await _db.UpdateAsync(profile);
                }

                if (sync) CloudSync.PushProfile(profile);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DataRepository] SaveUserProfile: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Suma monedas al perfil activo mediante UPDATE atómico en SQL,
        /// evitando condiciones de carrera entre awaits concurrentes.
        /// </summary>
        public async Task AddCoins(int amount)
        {
            try
            {
                int rows = await _db.ExecuteAsync(
                    "UPDATE UserProfiles SET Coins = Coins + ? " +
                    "WHERE Id = (SELECT Id FROM UserProfiles LIMIT 1)",
                    amount);

                if (rows == 0)
                    Debug.LogWarning("[DataRepository] AddCoins: no existe perfil de usuario.");
                else
                    CloudSync.PushCoinsDelta(amount);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DataRepository] AddCoins: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Descuenta monedas si hay saldo suficiente. El UPDATE es condicional en SQL:
        /// solo ejecuta el descuento si Coins >= amount en el momento de la escritura.
        /// Devuelve false si el saldo es insuficiente o no existe perfil.
        /// </summary>
        public async Task<bool> SpendCoins(int amount)
        {
            try
            {
                var profile = await _db.Table<UserProfile>().FirstOrDefaultAsync();
                if (profile == null || profile.Coins < amount) return false;

                int rows = await _db.ExecuteAsync(
                    "UPDATE UserProfiles SET Coins = Coins - ? WHERE Id = ? AND Coins >= ?",
                    amount, profile.Id, amount);

                if (rows > 0) CloudSync.PushCoinsDelta(-amount);
                return rows > 0;
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DataRepository] SpendCoins: {ex.Message}");
                return false;
            }
        }

        /// <summary>Fija el saldo sin subirlo (lo usa la sincronización con el saldo de Firestore).</summary>
        public async Task SetCoins(int coins)
        {
            try
            {
                await _db.ExecuteAsync(
                    "UPDATE UserProfiles SET Coins = ? WHERE Id = (SELECT Id FROM UserProfiles LIMIT 1)",
                    coins);
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DataRepository] SetCoins: {ex.Message}");
                throw;
            }
        }
    }
}
