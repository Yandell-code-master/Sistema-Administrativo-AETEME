namespace API.Util
{
    /// <summary>
    /// Formatea fechas en español y en hora de Costa Rica.
    /// </summary>
    public static class FormateadorFecha
    {
        // Costa Rica no tiene horario de verano: es UTC-6 todo el año.
        public static readonly TimeSpan DesfaseCostaRica = TimeSpan.FromHours(-6);
        private static readonly string[] Meses =
        [
            "enero", "febrero", "marzo", "abril", "mayo", "junio",
            "julio", "agosto", "septiembre", "octubre", "noviembre", "diciembre"
        ];

        /// <summary>
        /// Formatea la fecha UTC a la fecha de Costa Rica
        /// </summary>
        /// <param name="fechaUtc">Fecha UTC que queremos formatear</param>
        /// <returns>Devuelve la fecha formateada en horario de Costa Rica en String</returns>
        public static string FormatearFecha(DateTime fechaUtc)
        {
            var local = fechaUtc.ToUniversalTime() + DesfaseCostaRica;
            return $"{local.Day} de {Meses[local.Month - 1]} de {local.Year}";
        }
    }
}
