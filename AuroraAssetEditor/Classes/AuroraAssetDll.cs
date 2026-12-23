/// ************************************************************************************
/// ** Archivo:     AuroraAssetDll.cs
/// ** Autor:       MaesterRowen (Phoenix) - Mayo, 2015
/// ** Descripción: Clase envoltorio para interactuar con AuroraAsset.dll desde C#
/// ** Traducción al español por JRS11InGame
/// ************************************************************************************

using System;
using System.Runtime.InteropServices;

namespace PhoenixTools
{
    class AuroraAssetDll
    {
        [DllImport("AuroraAsset.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int ConvertImageToAsset(IntPtr imageData, int imageDataLen, int imageWidth, int imageHeight, int useCompression,
                                                           IntPtr headerData, out int headerDataLen, IntPtr videoData, out int videoDataLen);

        [DllImport("AuroraAsset.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int ConvertAssetToImage(IntPtr headerData, int headerDataLen, IntPtr videoData, int videoDataLen, IntPtr imageData, out int imageDataLen,
                                                            out int imageWidth, out int imageHeight );

        [DllImport("AuroraAsset.dll", CallingConvention = CallingConvention.Cdecl)]
        private static extern int ConvertDDSToImage(IntPtr ddsData, int ddsDataLen, IntPtr imageData, out int imageDataLen, out int imageWidth, out int imageHeight);

        /// <summary>
        /// Toma datos de píxeles sin procesar en formato ARGB lineal y produce una cabecera y datos de vídeo con formato .asset de Aurora.
        /// </summary>
        /// <param name="pixelData"></param>
        /// <param name="useCompression"></param>
        /// <param name="imageWidth"></param>
        /// <param name="imageHeight"></param>
        /// <param name="headerData"></param>
        /// <param name="videoData"></param>
        /// <returns></returns>
        public static bool ProcessImageToAsset(ref byte[] pixelData, int imageWidth, int imageHeight, bool useCompression, ref byte[] headerData, ref byte[] videoData)
        {
            IntPtr hd = IntPtr.Zero, vd = IntPtr.Zero, pd = IntPtr.Zero;
            try
            {
                bool status = false;

                // Guardamos el tamaño del array de píxeles para usarlo más tarde
                int pixelDataLen = pixelData.Length;
                if (pixelData == null || pixelDataLen == 0)
                {
                    return false;
                }

                // Copiamos los datos de píxeles a un búfer de memoria no administrada
                pd = Marshal.AllocHGlobal(pixelDataLen);
                Marshal.Copy(pixelData, 0, pd, pixelDataLen);

                // Creamos variables para contener los tamaños de los búferes
                int headerDataLen;
                int videoDataLen;
                int result = ConvertImageToAsset(pd, pixelDataLen, imageWidth, imageHeight, useCompression ? 1 : 0, IntPtr.Zero, out headerDataLen, IntPtr.Zero, out videoDataLen);
                if (result == 1)
                {
                    // Reservamos memoria no administrada para los datos del recurso
                    hd = Marshal.AllocHGlobal(headerDataLen);
                    vd = Marshal.AllocHGlobal(videoDataLen);

                    // Obtenemos los datos
                    result = ConvertImageToAsset(pd, pixelDataLen, imageWidth, imageHeight, useCompression ? 1 : 0, hd, out headerDataLen, vd, out videoDataLen);
                    if (result == 1)
                    {
                        // Copiamos la cabecera
                        headerData = new byte[headerDataLen];
                        Marshal.Copy(hd, headerData, 0, headerDataLen);

                        // Copiamos los datos de vídeo
                        videoData = new byte[videoDataLen];
                        Marshal.Copy(vd, videoData, 0, videoDataLen);

                        status = true;
                    }
                }
                return status;
            }
            catch( Exception e)
            {
                Console.WriteLine(e.Message);
            }
			finally {
				// Liberamos la memoria no administrada
                if (pd != IntPtr.Zero)
                    Marshal.FreeHGlobal(pd);
                if (hd != IntPtr.Zero)
                    Marshal.FreeHGlobal(hd);
                if (vd != IntPtr.Zero)
                    Marshal.FreeHGlobal(vd);
			}

            return false;
        }

        /// <summary>
        /// Toma la cabecera y los datos de vídeo del recurso y produce datos de píxeles sin procesar en formato BGRA.
        /// </summary>
        /// <param name="headerData"></param>
        /// <param name="videoData"></param>
        /// <param name="pixelData"></param>
        /// <param name="imageWidth"></param>
        /// <param name="imageHeight"></param>
        /// <returns></returns>
        public static bool ProcessAssetToImage(ref byte[] headerData, ref byte[] videoData, ref byte[] pixelData, out int imageWidth, out int imageHeight )
        {
            IntPtr hd = IntPtr.Zero, vd = IntPtr.Zero, pd = IntPtr.Zero;
            try
            {
                bool status = false;

                int headerDataLen = headerData.Length;
                int videoDataLen = videoData.Length;
                if (headerDataLen == 0 || videoDataLen == 0)
                {
                    imageWidth = 0;
                    imageHeight = 0;
                    return false;
                }

                // Copiamos los datos de píxeles a un búfer de memoria no administrada
                hd = Marshal.AllocHGlobal(headerDataLen);
                Marshal.Copy(headerData, 0, hd, headerDataLen);

                vd = Marshal.AllocHGlobal(videoDataLen);
                Marshal.Copy(videoData, 0, vd, videoDataLen);

                // Creamos variables para contener los tamaños de los búferes
                int imageDataLen;
                int result = ConvertAssetToImage( hd, headerDataLen, vd, videoDataLen, IntPtr.Zero, out imageDataLen, out imageWidth, out imageHeight );
                if (result == 1)
                {
                    // Reservamos memoria no administrada para los datos del recurso
                    pd = Marshal.AllocHGlobal(imageDataLen);

                    // Obtenemos los datos
                    result = ConvertAssetToImage(hd, headerDataLen, vd, videoDataLen, pd, out imageDataLen, out imageWidth, out imageHeight);
                    if (result == 1)
                    {
                        // Copiamos los datos de píxeles
                        pixelData = new byte[imageDataLen];
                        Marshal.Copy(pd, pixelData, 0, imageDataLen);
                        status = true;
                    }
                }
                return status;
            }
            catch (Exception e)
            {
                Console.WriteLine(e.Message);
            }
            finally
            {
                // Liberamos la memoria no administrada
                if (pd != IntPtr.Zero)
                    Marshal.FreeHGlobal(pd);
                if (hd != IntPtr.Zero)
                    Marshal.FreeHGlobal(hd);
                if (vd != IntPtr.Zero)
                    Marshal.FreeHGlobal(vd);
            }

            imageWidth = 0;
            imageHeight = 0;
            return false;
        }

        /// <summary>
        /// Toma los datos de una imagen DDS (con cabecera) y produce datos de píxeles sin procesar en formato BGRA.
        /// </summary>
        /// <param name="ddsData"></param>
        /// <param name="pixelData"></param>
        /// <param name="imageWidth"></param>
        /// <param name="imageHeight"></param>
        /// <returns></returns>
        public static bool ProcessDDSToImage(ref byte[] ddsData, ref byte[] pixelData, out int imageWidth, out int imageHeight)
        {
            IntPtr dds = IntPtr.Zero, pd = IntPtr.Zero;
            try
            {
                bool status = false;

                int ddsDataLen = ddsData.Length;
                if (ddsDataLen == 0)
                {
                    imageWidth = 0;
                    imageHeight = 0;
                    return false;
                }

                // Copiamos los datos de píxeles a un búfer de memoria no administrada
                dds = Marshal.AllocHGlobal(ddsDataLen);
                Marshal.Copy(ddsData, 0, dds, ddsDataLen);

                // Creamos variables para contener los tamaños de los búferes
                int imageDataLen;
                int result = ConvertDDSToImage(dds, ddsDataLen, IntPtr.Zero, out imageDataLen, out imageWidth, out imageHeight);
                if (result == 1)
                {
                    // Reservamos memoria no administrada para los datos del recurso
                    pd = Marshal.AllocHGlobal(imageDataLen);

                    // Obtenemos los datos
                    result = ConvertDDSToImage(dds, ddsDataLen, pd, out imageDataLen, out imageWidth, out imageHeight);
                    if (result == 1)
                    {
                        // Copiamos los datos de píxeles
                        pixelData = new byte[imageDataLen];
                        Marshal.Copy(pd, pixelData, 0, imageDataLen);
                        status = true;
                    }
                }
                return status;
            }
            catch (Exception e)
            {
                Console.WriteLine(e.Message);
            }
            finally
            {
                // Liberamos la memoria no administrada
                if (pd != IntPtr.Zero)
                    Marshal.FreeHGlobal(pd);
                if (dds != IntPtr.Zero)
                    Marshal.FreeHGlobal(dds);
            }

            imageWidth = 0;
            imageHeight = 0;
            return false;
        }
    }
}